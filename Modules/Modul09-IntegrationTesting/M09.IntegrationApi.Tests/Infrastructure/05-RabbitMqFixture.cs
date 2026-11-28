using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace M09.IntegrationApi.Tests.Infrastructure;

/// <summary>
/// Kuyruk integration testleri için tek kullanımlık GERÇEK RabbitMQ.
///
/// Fixture'ın iki rolü var:
///   • broker'ı başlatır ve bağlantı adresini verir (test edilen kod bu adrese yazar),
///   • testin TÜKETİCİ tarafıdır: kuyruktan mesajı test edilen koddan BAĞIMSIZ bir
///     bağlantıyla okur. Yazan ve okuyan aynı kod olursa, ikisi aynı hatayı paylaşabilir.
///
/// İmaj etiketi AÇIKÇA sabitlenir ("rabbitmq:4.1-alpine"): "latest" asla.
/// </summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.1-alpine")
        .WithCleanUp(true)
        .Build();

    private IConnection _connection = null!;
    private IChannel _channel = null!;

    /// <summary>Test edilen RabbitMqQueueService'e verilecek adres (port rastgeledir).</summary>
    public string ConnectionString => _rabbitMq.GetConnectionString();

    public async Task InitializeAsync()
    {
        // StartAsync, AMQP portu bağlantı kabul edene kadar bekler; sabit gecikme yok.
        await _rabbitMq.StartAsync();

        var factory = new ConnectionFactory { Uri = new Uri(ConnectionString) };
        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
    }

    public async Task DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    /// <summary>
    /// Kuyruktaki SIRADAKİ mesajı okur; kuyruk boşsa null döner.
    /// Bekleme gerekmez: RabbitMqQueueService publisher confirm ile çalışır,
    /// PublishAsync döndüğünde mesaj kuyruğa yazılmıştır.
    /// </summary>
    public async Task<BasicGetResult?> GetNextMessageAsync(string queueName)
    {
        await DeclareAsync(queueName);

        return await _channel.BasicGetAsync(queueName, autoAck: true);
    }

    /// <summary>Kuyruğu boşaltır — testler arası izolasyon.</summary>
    public async Task PurgeAsync(string queueName)
    {
        await DeclareAsync(queueName);
        await _channel.QueuePurgeAsync(queueName);
    }

    // Üretim koduyla AYNI tanım (kalıcı kuyruk); tanım idempotenttir.
    private Task DeclareAsync(string queueName) =>
        _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false);
}

/// <summary>
/// Docker isteyen testlerin ortak koleksiyonu: PostgreSQL ve RabbitMQ container'ları
/// BİR KEZ başlar, koleksiyondaki tüm sınıflar paylaşır. Aynı koleksiyondaki testler
/// sırayla çalışır; paylaşılan veritabanı ve kuyruk üzerinde yarış olmaz.
/// </summary>
[CollectionDefinition(Name)]
public sealed class DockerCollection : ICollectionFixture<PostgresFixture>, ICollectionFixture<RabbitMqFixture>
{
    public const string Name = "Docker altyapısı";
}
