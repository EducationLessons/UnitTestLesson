using M01.Foundations.Domain;

namespace M01.Foundations.Ports;

/// <summary>
/// Sepeti yabancı para biriminde fiyatlandırır.
///
/// Bu sınıf bir "sınır" (IExchangeRateProvider) ile konuştuğu için,
/// testinde o sınırı kontrol altına almamız gerekir. Modül 04 ve 05'te
/// bu sınırı taklit etmenin farklı yollarını göreceğiz.
/// </summary>
public sealed class PricingService(IExchangeRateProvider rateProvider)
{
    private readonly IExchangeRateProvider _rateProvider =
        rateProvider ?? throw new ArgumentNullException(nameof(rateProvider));

    /// <summary>Sepet toplamını verilen para biriminde döndürür.</summary>
    public async Task<decimal> TotalInAsync(
        Cart cart,
        string currency,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        var rate = await _rateProvider.GetTryRateAsync(currency, cancellationToken);

        if (rate <= 0)
        {
            throw new InvalidOperationException($"'{currency}' için geçersiz kur: {rate}");
        }

        // CancellationToken'ı aşağı doğru taşımak, iptal davranışının da
        // test edilebilir olmasını sağlar (bkz. Modül 05).
        // Sonucu iki ondalık basamağa yuvarlar; tam ortadaki değerleri sıfırdan uzağa yuvarlar.
        return decimal.Round(cart.Total() / rate, 2);
    }
}
