using System.Text;
using Confluent.Kafka;

namespace M10.ContainerApi.Messaging;

/// <summary>
/// Kafka yayıncısı.
///
/// Mesaj ANAHTARI müşteri e-postasıdır. Kafka aynı anahtarı her zaman aynı
/// bölüme (partition) yazar; sıra garantisi de yalnızca bölüm İÇİNDE vardır.
/// Sonuç: bir müşterinin talepleri, tüketiciye yayınlandığı sırayla ulaşır.
///
/// ProduceAsync, broker teslimi onaylayana kadar (delivery report) bekler.
/// </summary>
public sealed class KafkaTicketEventPublisher(IProducer<string, string> producer, string topic) : ITicketEventPublisher
{
    public const string EventTypeHeader = "event-type";

    public async Task PublishAsync(TicketCreated @event, CancellationToken cancellationToken = default)
    {
        var message = new Message<string, string>
        {
            Key = @event.CustomerEmail,
            Value = TicketEventSerializer.SerializeToString(@event),
            Headers = new Headers { { EventTypeHeader, Encoding.UTF8.GetBytes(TicketCreated.EventType) } },
        };

        await producer.ProduceAsync(topic, message, cancellationToken);
    }
}
