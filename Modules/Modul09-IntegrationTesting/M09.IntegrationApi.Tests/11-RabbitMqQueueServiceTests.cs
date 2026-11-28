using System.Text;
using FluentAssertions;
using M09.IntegrationApi.Messaging;
using M09.IntegrationApi.Tests.Infrastructure;
using RabbitMQ.Client;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// IQueueService'in GERÇEK implementasyonunun integration testi
/// Test edilen kod: M09.IntegrationApi/Messaging/11-QueueService.cs (RabbitMqQueueService)
///
/// Unit testte (09 numaralı dosya) IQueueService MOCK'tu: "PublishAsync çağrıldı" demek,
/// "mesaj kuyruğa ulaştı" demek DEĞİLDİR. O boşluğu bu testler kapatır.
///
/// Mock'un söyleyemediği, gerçek broker'ın söylediği şeyler:
///   • bağlantı kuruluyor ve kuyruk gerçekten oluşuyor mu?
///   • gövde kabloda hangi JSON biçiminde gidiyor (alan adları, sayı biçimi)?
///   • AMQP özellikleri (content-type, kalıcılık, tür) doğru mu?
///   • mesajlar gönderildiği sırayla mı teslim ediliyor?
///
/// Her test BENZERSİZ kuyruk adı kullanır → testler birbirine karışmaz.
/// Thread.Sleep / Task.Delay YOK: publisher confirm sayesinde PublishAsync döndüğünde
/// mesaj kuyruktadır.
///
/// DOCKER GEREKİR. Docker'sız çalıştırmak için: dotnet test --filter "Kapsam!=Docker"
/// </summary>
[Trait("Kapsam", "Docker")]
[Collection(DockerCollection.Name)]
public sealed class RabbitMqQueueServiceTests(RabbitMqFixture rabbitMq)
{
    [Fact]
    public async Task PublishAsync_WithEvent_WritesCamelCaseJsonToTheQueue()
    {
        var queueName = $"test-{Guid.NewGuid():N}";
        await using var queue = new RabbitMqQueueService(rabbitMq.ConnectionString);

        await queue.PublishAsync(queueName, new BookCreatedEvent(7, "978-975-000-007", "Kayıp Zaman", 189.90m));

        var message = await rabbitMq.GetNextMessageAsync(queueName);

        // KABLODAKİ SÖZLEŞME: bu mesajı başka bir dilde yazılmış servis de okuyabilir.
        // Alan adı değişirse (bookId → id) tüketiciler sessizce bozulur; bu test onu yakalar.
        //
        // Mock'la görülemeyecek bir ayrıntı: System.Text.Json ASCII dışı harfleri kaçışlı yazar
        // ("ı" → \u0131). Geçerli JSON'dur, her tüketici "Kayıp" olarak okur; ama gövdeyi
        // metin olarak arayan (grep, log filtresi) biri "Kayıp" kelimesini bulamaz.
        Encoding.UTF8.GetString(message!.Body.Span).Should().Be(
            """{"bookId":7,"isbn":"978-975-000-007","title":"Kay\u0131p Zaman","priceTry":189.90}""");
    }

    [Fact]
    public async Task PublishAsync_WithEvent_SetsAmqpPropertiesForDurableJsonMessage()
    {
        var queueName = $"test-{Guid.NewGuid():N}";
        await using var queue = new RabbitMqQueueService(rabbitMq.ConnectionString);

        await queue.PublishAsync(queueName, new BookCreatedEvent(7, "978-975-000-007", "Kayıp Zaman", 189.90m));

        var message = await rabbitMq.GetNextMessageAsync(queueName);

        message!.BasicProperties.ContentType.Should().Be("application/json");
        message.BasicProperties.Type.Should().Be(nameof(BookCreatedEvent));
        // Kalıcı mesaj: broker yeniden başlasa da kaybolmaz.
        message.BasicProperties.DeliveryMode.Should().Be(DeliveryModes.Persistent);
    }

    [Fact]
    public async Task PublishAsync_WithThreeEvents_DeliversThemInPublishOrder()
    {
        var queueName = $"test-{Guid.NewGuid():N}";
        await using var queue = new RabbitMqQueueService(rabbitMq.ConnectionString);

        await queue.PublishAsync(queueName, new BookCreatedEvent(1, "978-975-000-001", "Birinci", 10m));
        await queue.PublishAsync(queueName, new BookCreatedEvent(2, "978-975-000-002", "İkinci", 20m));
        await queue.PublishAsync(queueName, new BookCreatedEvent(3, "978-975-000-003", "Üçüncü", 30m));

        var first = await rabbitMq.GetNextMessageAsync(queueName);
        var second = await rabbitMq.GetNextMessageAsync(queueName);
        var third = await rabbitMq.GetNextMessageAsync(queueName);
        var fourth = await rabbitMq.GetNextMessageAsync(queueName);

        Encoding.UTF8.GetString(first!.Body.Span).Should().Contain("\"bookId\":1");
        Encoding.UTF8.GetString(second!.Body.Span).Should().Contain("\"bookId\":2");
        Encoding.UTF8.GetString(third!.Body.Span).Should().Contain("\"bookId\":3");
        fourth.Should().BeNull("üç mesaj gönderildi, dördüncüsü olmamalı");
    }

    [Fact]
    public async Task PublishAsync_WhenBrokerIsUnreachable_Throws()
    {
        // Mock asla hata vermez. Gerçek adaptör, broker yokken ne yapıyor?
        // Sessizce yutmuyor: BookService'e (ve kullanıcıya) hata olarak dönüyor.
        await using var queue = new RabbitMqQueueService("amqp://guest:guest@localhost:1");

        var act = () => queue.PublishAsync("test-unreachable", new BookCreatedEvent(1, "978-975-000-001", "Kitap", 10m));

        await act.Should().ThrowAsync<RabbitMQ.Client.Exceptions.BrokerUnreachableException>();
    }
}
