using M10.ContainerApi.Domain;
using RabbitMQ.Client;

namespace M10.ContainerApi.Messaging;

/// <summary>
/// RabbitMQ yayıncısı — olayları bir TOPIC exchange'e yazar.
///
/// Yönlendirme anahtarı (routing key) önceliği taşır:
///   ticket.created.low | normal | high | critical
/// Böylece "acil" kuyruğu yalnızca ilgilendiği anahtarlara bağlanabilir.
///
/// Kanal, publisher confirm AÇIK olarak oluşturulmalıdır: BasicPublishAsync
/// broker mesajı kabul edip yönlendirene kadar bekler. Testte bu, sabit bir
/// gecikme yerine GÖZLEMLENEBİLİR bir koşuldur.
/// </summary>
public sealed class RabbitMqTicketEventPublisher(IChannel channel, string exchange) : ITicketEventPublisher
{
    public const string RoutingKeyPrefix = "ticket.created.";

    public static string RoutingKeyFor(TicketPriority priority) =>
        RoutingKeyPrefix + priority.ToString().ToLowerInvariant();

    public async Task PublishAsync(TicketCreated @event, CancellationToken cancellationToken = default)
    {
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            // Kalıcı mesaj: broker yeniden başlasa da kaybolmasın.
            DeliveryMode = DeliveryModes.Persistent,
            // Tüketici tarafında mükerrer işlemeyi ayıklamak (idempotency) için.
            MessageId = @event.Reference,
            Type = TicketCreated.EventType,
        };

        await channel.BasicPublishAsync(
            exchange,
            RoutingKeyFor(@event.Priority),
            mandatory: false,
            basicProperties: properties,
            body: TicketEventSerializer.Serialize(@event),
            cancellationToken: cancellationToken);
    }
}
