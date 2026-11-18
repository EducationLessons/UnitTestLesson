using System.Text;
using System.Threading.Channels;
using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Messaging;
using M10.ContainerApi.Tests.Infrastructure;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 06 — "Mesaj broker'larını GERÇEK protokolle test et" (RabbitMQ)
///
/// Bellek içi bir sahte kuyruk şunları SÖYLEYEMEZ:
///   • routing key ↔ binding eşleşmesi gerçekten doğru mu?
///   • gövde ve AMQP özellikleri (content-type, message-id) kabloda bozulmadan gidiyor mu?
///   • ack edilmeyen mesaj tüketici çökünce GERÇEKTEN yeniden teslim ediliyor mu?
///
/// Kurallar:
///   • her test BENZERSİZ exchange/kuyruk adı kullanır,
///   • bekleme SINIRLIDIR ve gözlemlenebilir bir koşula bağlıdır (Thread.Sleep yok),
///   • altyapı çağrıları değil, İŞ OLAYLARI doğrulanır.
/// </summary>
public class RabbitMqMessagingTests(RabbitMqFixture fixture) : IClassFixture<RabbitMqFixture>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static string Unique(string name) => $"{name}-{Guid.NewGuid():N}";

    private static TicketCreated NewEvent(string reference, TicketPriority priority) =>
        new(reference, "Kargo gecikmesi", "musteri@ornek.com", priority, Now);

    [Fact]
    public async Task PublishedEvent_IsConsumedWithIntactBodyAndProperties()
    {
        // Arrange — benzersiz exchange + kuyruk; testler birbirine karışmaz.
        await using var channel = await fixture.CreateConfirmingChannelAsync();
        var exchange = Unique("tickets");
        var queue = Unique("all-tickets");

        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Topic);
        await channel.QueueDeclareAsync(queue, durable: false, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(queue, exchange, routingKey: "ticket.created.*");

        // Tüketici, gelen mesajları bir Channel'a yazar; test oradan SINIRLI süreyle okur.
        var received = Channel.CreateUnbounded<BasicDeliverEventArgs>();
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            // Gövde, olay işleyicisi bitince geri dönüşüme gider: KOPYALAYARAK sakla.
            await received.Writer.WriteAsync(CopyOf(delivery));
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };
        await channel.BasicConsumeAsync(queue, autoAck: false, consumer);

        var publisher = new RabbitMqTicketEventPublisher(channel, exchange);
        var published = NewEvent("DST-3001", TicketPriority.High);

        // Act
        await publisher.PublishAsync(published);

        // Assert — sabit gecikme YOK: mesaj gelince ya da süre dolunca devam.
        using var cts = new CancellationTokenSource(Timeout);
        var delivery = await received.Reader.ReadAsync(cts.Token);

        TicketEventSerializer.Deserialize(delivery.Body.Span).Should().Be(published);
        delivery.RoutingKey.Should().Be("ticket.created.high");
        delivery.BasicProperties.ContentType.Should().Be("application/json");
        delivery.BasicProperties.MessageId.Should().Be("DST-3001");
        delivery.BasicProperties.Type.Should().Be(nameof(TicketCreated));

        // Kablodaki sözleşme: enum METİN olarak gidiyor.
        Encoding.UTF8.GetString(delivery.Body.Span).Should().Contain("\"priority\":\"High\"");
    }

    [Fact]
    public async Task TopicRouting_DeliversOnlyMatchingPrioritiesToUrgentQueue()
    {
        // Arrange — "acil" kuyruğu yalnızca high ve critical'a bağlı;
        // "tümü" kuyruğu joker (*) ile her önceliği alır.
        await using var channel = await fixture.CreateConfirmingChannelAsync();
        var exchange = Unique("tickets");
        var urgentQueue = Unique("urgent");
        var allQueue = Unique("all");

        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Topic);
        await channel.QueueDeclareAsync(urgentQueue, durable: false, exclusive: false, autoDelete: false);
        await channel.QueueDeclareAsync(allQueue, durable: false, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(urgentQueue, exchange, RabbitMqTicketEventPublisher.RoutingKeyFor(TicketPriority.High));
        await channel.QueueBindAsync(urgentQueue, exchange, RabbitMqTicketEventPublisher.RoutingKeyFor(TicketPriority.Critical));
        await channel.QueueBindAsync(allQueue, exchange, "ticket.created.*");

        var publisher = new RabbitMqTicketEventPublisher(channel, exchange);

        // Act — publisher confirm sayesinde her çağrı, broker mesajı
        // YÖNLENDİRDİKTEN sonra döner. Kuyruk sayıları artık güvenilirdir.
        await publisher.PublishAsync(NewEvent("DST-LOW", TicketPriority.Low));
        await publisher.PublishAsync(NewEvent("DST-CRIT", TicketPriority.Critical));
        await publisher.PublishAsync(NewEvent("DST-NORM", TicketPriority.Normal));

        // Assert
        (await channel.MessageCountAsync(allQueue)).Should().Be(3u);
        (await channel.MessageCountAsync(urgentQueue)).Should().Be(1u);

        var urgent = await channel.BasicGetAsync(urgentQueue, autoAck: true);
        urgent.Should().NotBeNull();
        TicketEventSerializer.Deserialize(urgent!.Body.Span).Reference.Should().Be("DST-CRIT");
    }

    [Fact]
    public async Task UnacknowledgedMessage_IsRedelivered_WhenConsumerCrashes()
    {
        // Arrange
        var exchange = Unique("tickets");
        var queue = Unique("work");

        await using (var setup = await fixture.CreateConfirmingChannelAsync())
        {
            await setup.ExchangeDeclareAsync(exchange, ExchangeType.Topic);
            await setup.QueueDeclareAsync(queue, durable: false, exclusive: false, autoDelete: false);
            await setup.QueueBindAsync(queue, exchange, "ticket.created.*");
            await new RabbitMqTicketEventPublisher(setup, exchange)
                .PublishAsync(NewEvent("DST-4001", TicketPriority.Normal));
        }

        // Act — ilk tüketici mesajı ALIR ama ACK etmeden "çöker" (kanal kapanır).
        var crashingConsumer = await fixture.Connection.CreateChannelAsync();
        var firstAttempt = await crashingConsumer.BasicGetAsync(queue, autoAck: false);
        firstAttempt.Should().NotBeNull();
        firstAttempt!.Redelivered.Should().BeFalse("ilk teslim");
        await crashingConsumer.CloseAsync();
        await crashingConsumer.DisposeAsync();

        // Assert — broker mesajı kuyruğa GERİ koyar ve yeniden teslim eder.
        await using var healthyConsumer = await fixture.Connection.CreateChannelAsync();
        var secondAttempt = await WaitForMessageAsync(healthyConsumer, queue);

        secondAttempt.Redelivered.Should().BeTrue("ack edilmeyen mesaj kaybolmaz, yeniden gelir");
        TicketEventSerializer.Deserialize(secondAttempt.Body.Span).Reference.Should().Be("DST-4001");

        // Tüketici idempotent olmalıdır: aynı MessageId ikinci kez gelebilir.
        secondAttempt.BasicProperties.MessageId.Should().Be(firstAttempt.BasicProperties.MessageId);

        await healthyConsumer.BasicAckAsync(secondAttempt.DeliveryTag, multiple: false);
        (await healthyConsumer.MessageCountAsync(queue)).Should().Be(0u);
    }

    /// <summary>
    /// Gözlemlenebilir koşulu (kuyrukta mesaj var mı?) SINIRLI süreyle yoklar.
    /// Süre dolarsa test AÇIK bir mesajla kırılır; sonsuza kadar asılı kalmaz.
    /// </summary>
    private static async Task<BasicGetResult> WaitForMessageAsync(IChannel channel, string queue)
    {
        var deadline = DateTime.UtcNow + Timeout;
        while (DateTime.UtcNow < deadline)
        {
            var result = await channel.BasicGetAsync(queue, autoAck: false);
            if (result is not null)
            {
                return result;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        throw new TimeoutException($"'{queue}' kuyruğunda {Timeout.TotalSeconds} sn içinde mesaj görülmedi.");
    }

    private static BasicDeliverEventArgs CopyOf(BasicDeliverEventArgs delivery) => new(
        delivery.ConsumerTag,
        delivery.DeliveryTag,
        delivery.Redelivered,
        delivery.Exchange,
        delivery.RoutingKey,
        delivery.BasicProperties,
        delivery.Body.ToArray(),
        delivery.CancellationToken);
}
