using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Domain.Events;

/// <summary>Tüm alan olaylarının ortak sözleşmesi.</summary>
public interface IDomainEvent
{
    /// <summary>Olayın gerçekleştiği an (dışarıdan verilir — deterministik test için).</summary>
    DateTimeOffset OccurredAt { get; }
}

/// <summary>
/// ALAN OLAYI (Domain Event)
///
/// Olaylar TAMAMLANMIŞ bir iş gerçeğini bildirir — bu yüzden GEÇMİŞ ZAMAN kullanılır.
/// Test odağı:
///   • olay ANLAMLI VERİYLE yayınlandı mı?
///   • ERKEN veya MÜKERRER yayınlanmadı mı?
/// </summary>
public sealed record OrderPlaced(OrderId OrderId, CustomerId CustomerId, Money Total, DateTimeOffset OccurredAt)
    : IDomainEvent;

/// <summary>Sipariş iptal edildiğinde yayınlanır.</summary>
public sealed record OrderCancelled(OrderId OrderId, string Reason, DateTimeOffset OccurredAt)
    : IDomainEvent;
