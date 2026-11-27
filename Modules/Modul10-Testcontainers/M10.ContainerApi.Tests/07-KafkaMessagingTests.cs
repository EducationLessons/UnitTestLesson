using System.Text;
using Confluent.Kafka;
using FluentAssertions;
using M10.ContainerApi.Domain;
using M10.ContainerApi.Messaging;
using M10.ContainerApi.Tests.Infrastructure;

namespace M10.ContainerApi.Tests;

/// <summary>
/// KONU 06 — "Mesaj broker'larını GERÇEK protokolle test et" (Kafka)
///
/// Kafka'nın riskleri, sahte bir "liste" ile taklit edilemeyecek kadar
/// protokole özgüdür:
///   • sıra garantisi yalnızca BÖLÜM (partition) içindedir → anahtar seçimi kritiktir,
///   • consumer group, kaldığı yeri COMMIT edilen offset ile hatırlar,
///   • başlıklar (headers) ve gövde kabloda bayt olarak taşınır.
///
/// Kurallar: benzersiz konu (topic) ve grup adı, SINIRLI bekleme, iş olayı assert'i.
/// </summary>
public class KafkaMessagingTests(KafkaFixture fixture) : IClassFixture<KafkaFixture>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static string Unique(string name) => $"{name}-{Guid.NewGuid():N}";

    private static TicketCreated NewEvent(string reference, string customerEmail) =>
        new(reference, "Fatura hatası", customerEmail, TicketPriority.Normal, Now);

    [Fact]
    public async Task PublishedEvent_RoundTripsWithKeyAndEventTypeHeader()
    {
        // Arrange
        var topic = Unique("ticket-events");
        await fixture.CreateTopicAsync(topic, partitions: 1);

        using var producer = fixture.CreateProducer();
        var publisher = new KafkaTicketEventPublisher(producer, topic);
        var published = NewEvent("DST-5001", "ayse@ornek.com");

        // Act — ProduceAsync, broker teslimi onaylayınca döner.
        await publisher.PublishAsync(published);

        // Assert
        using var consumer = fixture.CreateConsumer(Unique("roundtrip-group"));
        consumer.Subscribe(topic);
        var result = ConsumeExactly(consumer, 1).Single();

        result.Message.Key.Should().Be("ayse@ornek.com");
        TicketEventSerializer.Deserialize(result.Message.Value).Should().Be(published);
        Encoding.UTF8.GetString(result.Message.Headers.GetLastBytes(KafkaTicketEventPublisher.EventTypeHeader))
            .Should().Be(nameof(TicketCreated));

        consumer.Close();
    }

    [Fact]
    public async Task EventsWithSameKey_ArriveInPublishOrder_OnASinglePartition()
    {
        // Arrange — 3 bölümlü konu: sıra, konu GENELİNDE garanti DEĞİLDİR.
        var topic = Unique("ticket-events");
        await fixture.CreateTopicAsync(topic, partitions: 3);

        using var producer = fixture.CreateProducer();
        var publisher = new KafkaTicketEventPublisher(producer, topic);

        // Act — iki müşterinin talepleri iç içe yayınlanıyor.
        for (var i = 1; i <= 5; i++)
        {
            await publisher.PublishAsync(NewEvent($"AYSE-{i}", "ayse@ornek.com"));
            await publisher.PublishAsync(NewEvent($"MEHMET-{i}", "mehmet@ornek.com"));
        }

        using var consumer = fixture.CreateConsumer(Unique("ordering-group"));
        consumer.Subscribe(topic);
        var results = ConsumeExactly(consumer, 10);

        // Assert — her müşteri için: TEK bölüm ve yayın sırası korunmuş.
        foreach (var customer in new[] { "ayse@ornek.com", "mehmet@ornek.com" })
        {
            var ofCustomer = results.Where(r => r.Message.Key == customer).ToList();

            ofCustomer.Select(r => r.Partition.Value).Distinct().Should().ContainSingle(
                "aynı anahtar her zaman aynı bölüme yazılır");

            var prefix = customer.StartsWith("ayse") ? "AYSE" : "MEHMET";
            ofCustomer.Select(r => TicketEventSerializer.Deserialize(r.Message.Value).Reference)
                .Should().Equal(Enumerable.Range(1, 5).Select(i => $"{prefix}-{i}"));
        }

        consumer.Close();
    }

    [Fact]
    public async Task ConsumerGroup_ResumesFromCommittedOffset_AfterRestart()
    {
        // Arrange
        var topic = Unique("ticket-events");
        var groupId = Unique("support-dashboard");
        await fixture.CreateTopicAsync(topic, partitions: 1);

        using var producer = fixture.CreateProducer();
        var publisher = new KafkaTicketEventPublisher(producer, topic);

        await publisher.PublishAsync(NewEvent("DST-6001", "ayse@ornek.com"));
        await publisher.PublishAsync(NewEvent("DST-6002", "ayse@ornek.com"));

        // İlk tüketici örneği iki olayı işler ve offset'i COMMIT eder.
        using (var firstRun = fixture.CreateConsumer(groupId))
        {
            firstRun.Subscribe(topic);
            var processed = ConsumeExactly(firstRun, 2);
            firstRun.Commit(processed[^1]);
            firstRun.Close();
        }

        // Act — servis kapalıyken yeni bir olay geliyor; sonra servis yeniden başlıyor.
        await publisher.PublishAsync(NewEvent("DST-6003", "ayse@ornek.com"));

        using var secondRun = fixture.CreateConsumer(groupId);
        secondRun.Subscribe(topic);
        var afterRestart = ConsumeExactly(secondRun, 1).Single();

        // Assert — AYNI grup kaldığı yerden devam eder: eski olaylar tekrar işlenmez.
        // "Hiç mesaj gelmedi mi?" diye sabit süre beklemek yerine, bilinen son olayın
        // İLK gelen olay olduğunu doğruluyoruz.
        TicketEventSerializer.Deserialize(afterRestart.Message.Value).Reference.Should().Be("DST-6003");
        secondRun.Close();

        // Karşılaştırma: YENİ bir grup, offset'i olmadığı için en baştan okur.
        using var newGroup = fixture.CreateConsumer(Unique("audit"));
        newGroup.Subscribe(topic);
        ConsumeExactly(newGroup, 3)
            .Select(r => TicketEventSerializer.Deserialize(r.Message.Value).Reference)
            .Should().Equal("DST-6001", "DST-6002", "DST-6003");
        newGroup.Close();
    }

    /// <summary>
    /// Tam olarak <paramref name="count"/> mesaj gelene kadar SINIRLI süreyle okur.
    /// Süre dolarsa kaç mesaj geldiğini söyleyen AÇIK bir hata verir.
    /// </summary>
    private static List<ConsumeResult<string, string>> ConsumeExactly(
        IConsumer<string, string> consumer, int count)
    {
        var results = new List<ConsumeResult<string, string>>();
        var deadline = DateTime.UtcNow + Timeout;

        while (results.Count < count && DateTime.UtcNow < deadline)
        {
            var result = consumer.Consume(TimeSpan.FromMilliseconds(250));
            if (result is not null && !result.IsPartitionEOF)
            {
                results.Add(result);
            }
        }

        if (results.Count < count)
        {
            throw new TimeoutException(
                $"{Timeout.TotalSeconds} sn içinde {count} mesaj bekleniyordu, {results.Count} geldi.");
        }

        return results;
    }
}
