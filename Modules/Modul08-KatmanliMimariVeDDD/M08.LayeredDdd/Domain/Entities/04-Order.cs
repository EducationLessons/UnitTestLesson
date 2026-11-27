using M08.LayeredDdd.Domain.Events;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Domain.Entities;

/// <summary>Sipariş durumu.</summary>
public enum OrderStatus { Draft = 0, Placed = 1, Cancelled = 2 }

/// <summary>Sipariş satırı — Order aggregate'inin İÇİNDE yaşar.</summary>
public sealed record OrderLine(string ProductCode, int Quantity, Money UnitPrice)
{
    public Money LineTotal => UnitPrice.Multiply(Quantity);
}

/// <summary>
/// AGGREGATE ROOT (Kök Bütünlük Birimi)
///
/// Üç farklı test odağı:
///   • VARLIK (Entity)  : KİMLİK ve DURUM GEÇİŞLERİ (aynı Id → aynı sipariş).
///   • AGGREGATE        : TUTARLILIK SINIRI içindeki DEĞİŞMEZLER (invariants).
///   • ALAN OLAYLARI    : doğru anda, doğru veriyle yayınlanma.
///
/// DEĞİŞMEZLER:
///   1. Boş sipariş verilemez.
///   2. Verilmiş (Placed) bir siparişe satır eklenemez.
///   3. Sipariş toplamı üst limiti aşamaz.
///   4. Verilmemiş sipariş iptal edilemez; iptal edilen tekrar iptal edilemez.
/// </summary>
public sealed class Order
{
    /// <summary>Tek bir siparişin geçemeyeceği üst limit.</summary>
    public static readonly Money MaxTotal = Money.Try(500_000m);

    private readonly List<OrderLine> _lines = [];
    private readonly List<IDomainEvent> _events = [];

    public Order(OrderId id, CustomerId customerId)
    {
        Id = id;
        CustomerId = customerId;
        Status = OrderStatus.Draft;
    }

    public OrderId Id { get; }

    public CustomerId CustomerId { get; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    /// <summary>Henüz yayınlanmamış alan olayları.</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _events;

    public Money Total =>
        _lines.Count == 0
            ? Money.Try(0m)
            : _lines.Select(l => l.LineTotal).Aggregate((a, b) => a.Add(b));

    /// <summary>Satır ekler. DEĞİŞMEZ #2 ve #3 burada korunur.</summary>
    public void AddLine(string productCode, int quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Yalnızca taslak siparişe satır eklenebilir. Mevcut durum: {Status}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(productCode);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var candidate = new OrderLine(productCode, quantity, unitPrice);

        // DEĞİŞMEZ #3: limit kontrolü, satır EKLENMEDEN önce yapılır.
        // Böylece geçersiz duruma HİÇ girilmez (bu, "geçersiz durum oluşamaz"ın karşılığıdır).
        var projectedTotal = Total.Add(candidate.LineTotal);
        if (projectedTotal.Amount > MaxTotal.Amount)
        {
            throw new InvalidOperationException(
                $"Sipariş toplamı {MaxTotal} limitini aşamaz. Denenen: {projectedTotal}.");
        }

        _lines.Add(candidate);
    }

    /// <summary>Siparişi verir. DEĞİŞMEZ #1 burada korunur ve OLAY yayınlanır.</summary>
    public void Place(DateTimeOffset now)
    {
        if (Status != OrderStatus.Draft)
        {
            throw new InvalidOperationException($"Sipariş zaten {Status} durumunda.");
        }

        if (_lines.Count == 0)
        {
            throw new InvalidOperationException("Boş sipariş verilemez.");
        }

        Status = OrderStatus.Placed;

        // Olay TAM OLARAK BİR KEZ ve durum değiştikten SONRA yayınlanır.
        _events.Add(new OrderPlaced(Id, CustomerId, Total, now));
    }

    /// <summary>Siparişi iptal eder. DEĞİŞMEZ #4 burada korunur.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (Status != OrderStatus.Placed)
        {
            throw new InvalidOperationException(
                $"Yalnızca verilmiş sipariş iptal edilebilir. Mevcut durum: {Status}.");
        }

        Status = OrderStatus.Cancelled;
        _events.Add(new OrderCancelled(Id, reason, now));
    }

    /// <summary>Olaylar yayınlandıktan sonra kuyruğu temizler.</summary>
    public IReadOnlyList<IDomainEvent> DequeueEvents()
    {
        var snapshot = _events.ToList();
        _events.Clear();
        return snapshot;
    }

    /// <summary>
    /// VARLIK EŞİTLİĞİ: alanlara değil, KİMLİĞE bakılır.
    /// İki farklı satır listesine sahip iki Order, aynı Id'ye sahipse AYNI siparişdir.
    /// </summary>
    public override bool Equals(object? obj) => obj is Order other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();
}
