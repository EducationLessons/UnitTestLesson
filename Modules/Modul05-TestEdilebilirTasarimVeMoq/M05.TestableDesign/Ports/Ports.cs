using M05.TestableDesign.Domain;

namespace M05.TestableDesign.Ports;

/// <summary>Ödeme ağ geçidi yanıtı.</summary>
public sealed record Authorization(bool Approved, string? Reference, string? DeclineReason)
{
    public static Authorization Approve(string reference) => new(true, reference, null);
    public static Authorization Decline(string reason) => new(false, null, reason);
}

/// <summary>
/// Ödeme ağ geçidi: SÜREÇ DIŞI sınır. Yavaş, para harcar, her zaman ayakta değildir.
/// Unit testte mutlaka taklit edilir.
/// </summary>
public interface IPaymentGateway
{
    Task<Authorization> AuthorizeAsync(Money amount, CancellationToken cancellationToken = default);

    Task CaptureAsync(string reference, Money amount, CancellationToken cancellationToken = default);
}

/// <summary>Kupon deposu (veritabanı sınırı).</summary>
public interface ICouponRepository
{
    Task<Coupon?> FindAsync(string code, CancellationToken cancellationToken = default);
}
