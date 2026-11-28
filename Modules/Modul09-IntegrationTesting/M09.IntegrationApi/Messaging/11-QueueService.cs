using System.Text.Json;
using RabbitMQ.Client;

namespace M09.IntegrationApi.Messaging;

/// <summary>
/// Kuyruğa mesaj gönderme SOYUTLAMASI.
///
/// BookService RabbitMQ'yu bilmez, yalnızca bu arayüzü bilir. Böylece:
///   • UNIT testte arayüzün sahtesi (mock) verilir → "olay gönderildi mi?" broker'sız test edilir,
///   • INTEGRATION testte GERÇEK RabbitMqQueueService verilir → mesaj gerçek kuyruktan okunur.
/// </summary>
public interface IQueueService
{
    Task PublishAsync<T>(string queueName, T message, CancellationToken cancellationToken = default);
}

/// <summary>Uygulamanın kullandığı kuyruk adları.</summary>
public static class QueueNames
{
    public const string BookCreated = "book-created";
}

/// <summary>Yeni kitap eklendiğinde yayınlanan olay.</summary>
public sealed record BookCreatedEvent(int BookId, string Isbn, string Title, decimal PriceTry);

/// <summary>
/// GERÇEK implementasyon: mesajı RabbitMQ kuyruğuna JSON olarak yazar.
///
/// Buradaki kodun doğruluğu yalnızca gerçek bir broker ile kanıtlanabilir:
/// bağlantı, kuyruk tanımı, JSON gövde, AMQP özellikleri (content-type, kalıcılık).
/// Bu yüzden bu sınıf MOCK'LANARAK değil, integration testle test edilir.
///
/// Bağlantı İLK mesajda açılır: RabbitMQ kapalıyken uygulama yine ayağa kalkar.
/// Kanal, publisher confirm AÇIK oluşturulur: BasicPublishAsync, broker mesajı kabul
/// edene kadar bekler. Testte bu, sabit gecikme yerine GÖZLEMLENEBİLİR bir koşuldur.
/// </summary>
public sealed class RabbitMqQueueService(string connectionString) : IQueueService, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // IChannel aynı anda birden fazla iş parçacığından kullanılamaz; yayınları sıraya sokuyoruz.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync<T>(string queueName, T message, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var channel = await GetChannelAsync(cancellationToken);

            // Kalıcı kuyruk: broker yeniden başlasa da kuyruk durur. Tanım idempotenttir.
            await channel.QueueDeclareAsync(
                queueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Type = typeof(T).Name,
            };

            // Varsayılan exchange (""): routing key = kuyruk adı.
            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: queueName,
                mandatory: true,
                basicProperties: properties,
                body: JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions),
                cancellationToken: cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            return _channel;
        }

        var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _gate.Dispose();
    }
}
