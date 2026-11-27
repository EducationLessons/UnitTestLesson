using Confluent.Kafka;
using Confluent.Kafka.Admin;
using RabbitMQ.Client;
using Testcontainers.Kafka;
using Testcontainers.RabbitMq;

namespace M10.ContainerApi.Tests.Infrastructure;

/// <summary>
/// KONU 02 — "Senaryonun İHTİYACI KADAR altyapı başlat"
///
/// Broker'lar PostgreSQL + Redis koleksiyonuna EKLENMEDİ. Eklenseydi, sadece
/// önbellek testini çalıştırmak isteyen biri de RabbitMQ ve Kafka'yı beklerdi.
/// Her broker kendi sınıf fixture'ında (IClassFixture) yaşar; yalnızca onu
/// isteyen test sınıfı çalıştığında başlar.
///
/// İMAJ ETİKETİ AÇIKÇA SABİTLENİR: "rabbitmq:4.1-alpine" — "latest" ASLA.
/// </summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.1-alpine")
        .WithCleanUp(true)
        .Build();

    public IConnection Connection { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // StartAsync, AMQP portu bağlantı kabul edene kadar bekler (wait strategy).
        await _rabbitMq.StartAsync();

        var factory = new ConnectionFactory { Uri = new Uri(_rabbitMq.GetConnectionString()) };
        Connection = await factory.CreateConnectionAsync();
    }

    public async Task DisposeAsync()
    {
        await Connection.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    /// <summary>
    /// Publisher confirm AÇIK kanal: BasicPublishAsync, broker mesajı kabul edip
    /// kuyruklara yönlendirene kadar döner. Sonraki assert'ler için güvenli zemin.
    /// </summary>
    public Task<IChannel> CreateConfirmingChannelAsync() =>
        Connection.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true));
}

/// <summary>
/// Kafka fixture'ı.
///
/// KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS=0: Broker varsayılan olarak yeni bir
/// consumer group'u 3 saniye bekletir (üretimde gereksiz rebalance'ları önler).
/// Testte bu sadece yavaşlıktır; sıfırlıyoruz.
/// </summary>
public sealed class KafkaFixture : IAsyncLifetime
{
    private readonly KafkaContainer _kafka = new KafkaBuilder("confluentinc/cp-kafka:7.9.0")
        .WithEnvironment("KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS", "0")
        .WithCleanUp(true)
        .Build();

    public string BootstrapServers => _kafka.GetBootstrapAddress();

    public Task InitializeAsync() => _kafka.StartAsync();

    public Task DisposeAsync() => _kafka.DisposeAsync().AsTask();

    /// <summary>
    /// Konuyu (topic) AÇIKÇA oluşturur. Otomatik oluşturmaya güvenmek, bölüm
    /// sayısını broker varsayılanına bırakmak ve ilk mesajda yarış durumu demektir.
    /// </summary>
    public async Task CreateTopicAsync(string topic, int partitions)
    {
        using var admin = new AdminClientBuilder(
            new AdminClientConfig { BootstrapServers = BootstrapServers }).Build();

        await admin.CreateTopicsAsync(
        [
            new TopicSpecification { Name = topic, NumPartitions = partitions, ReplicationFactor = 1 },
        ]);
    }

    public IProducer<string, string> CreateProducer() =>
        new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = BootstrapServers,
            // İdempotent üretici: yeniden denemeler sırayı bozmaz, mükerrer yazmaz.
            EnableIdempotence = true,
        }).Build();

    public IConsumer<string, string> CreateConsumer(string groupId) =>
        new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = BootstrapServers,
            GroupId = groupId,
            // Grubun kayıtlı offset'i yoksa EN BAŞTAN oku.
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // Offset'i iş BİTİNCE elle commit ediyoruz (at-least-once).
            EnableAutoCommit = false,
        }).Build();
}
