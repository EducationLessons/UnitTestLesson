namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 4 — BAKIM KOLAYLIĞI için test edilecek kod. Testi: aynı klasördeki 02 numaralı dosya.
///
/// Kurallar:
///   • 500 TL ve üzeri siparişte standart kargo ücretsizdir.
///   • 500 TL altında kargo 30 TL'dir.
///   • Hızlı teslimat her zaman 20 TL ek ücret alır.
///   • Sipariş tutarı negatif olamaz.
/// </summary>
public static class ShippingFeeCalculator
{
    public const decimal FreeShippingThreshold = 500m;

    public static decimal Calculate(decimal orderTotal, bool isExpress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(orderTotal);

        var fee = orderTotal >= FreeShippingThreshold ? 0m : 30m;

        return isExpress ? fee + 20m : fee;
    }
}
