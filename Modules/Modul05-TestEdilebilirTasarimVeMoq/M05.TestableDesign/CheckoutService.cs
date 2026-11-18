using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using Microsoft.Extensions.Logging;

namespace M05.TestableDesign.CheckoutFeature;

/// <summary>Ödeme sonucunu anlatan sonuç nesnesi.</summary>
public sealed record CheckoutResult(bool IsSuccessful, string? Reference, Money Charged, string? Failure)
{
    public static CheckoutResult Success(string reference, Money charged) =>
        new(true, reference, charged, null);

    public static CheckoutResult Failed(string reason) =>
        new(false, null, Money.Try(0m), reason);
}

/// <summary>
/// KONU 01–02 — "Bağımlılıklar test maliyetini belirler" ve
///              "Soyutlama + DI dikiş yeri (seam) yaratır"
///
/// Bu sınıfın constructor'ı, test maliyetini AÇIKÇA ilan eder:
/// 4 bağımlılık görüyorsanız, testte 4 şeyi kontrol etmeniz gerekir.
///
/// Dikkat edilecekler:
///   • Zaman DIŞARIDAN gelir (TimeProvider) → DateTime.UtcNow YOK.
///   • Sınırlar DAR arayüzlerdir; "mock edebilelim diye" değil,
///     gerçekten farklı teknolojilerle değiştirilebildikleri için vardır.
///   • CancellationToken aşağı doğru taşınır.
/// </summary>
public sealed class CheckoutService(
    IPaymentGateway paymentGateway,
    ICouponRepository couponRepository,
    TimeProvider timeProvider,
    ILogger<CheckoutService> logger)
{
    /// <summary>Kupon bulunamadı / süresi geçti gibi durumlarda kullanılan log olayı.</summary>
    public static readonly EventId CouponRejected = new(1001, nameof(CouponRejected));

    public async Task<CheckoutResult> PayAsync(
        Money total,
        string? couponCode,
        CancellationToken cancellationToken = default)
    {
        if (total.Amount <= 0)
        {
            return CheckoutResult.Failed("Tutar pozitif olmalıdır.");
        }

        var payable = total;

        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            var coupon = await couponRepository.FindAsync(couponCode, cancellationToken);

            // "Şu an" DIŞARIDAN geliyor: testte istediğimiz zamana ışınlanabiliriz.
            var now = timeProvider.GetUtcNow();

            if (coupon is null || !coupon.IsValidAt(now))
            {
                // Yapılandırılmış (structured) log: mesaj metnini değil,
                // olay kimliğini ve özellikleri sözleşme kabul ediyoruz.
                logger.LogWarning(
                    CouponRejected,
                    "Kupon reddedildi. Kod: {CouponCode}",
                    couponCode);
            }
            else
            {
                var discount = Money.Try(
                    decimal.Round(total.Amount * coupon.DiscountRate, 2, MidpointRounding.AwayFromZero));
                payable = total.Subtract(discount);
            }
        }

        var authorization = await paymentGateway.AuthorizeAsync(payable, cancellationToken);

        if (!authorization.Approved)
        {
            return CheckoutResult.Failed(authorization.DeclineReason ?? "Ödeme reddedildi.");
        }

        await paymentGateway.CaptureAsync(authorization.Reference!, payable, cancellationToken);

        return CheckoutResult.Success(authorization.Reference!, payable);
    }
}
