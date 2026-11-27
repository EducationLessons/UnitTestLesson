namespace M01.Foundations.Domain;

/// <summary>
/// SAF (pure) iş kuralı: aynı girdiye her zaman aynı çıktıyı verir.
/// Veritabanı, ağ, saat veya rastgelelik kullanmaz.
///
/// MODÜL 01 ANA FİKRİ:
/// "Unit test" derken kastettiğimiz şey tam olarak buradaki gibi kodu test etmektir.
/// Bu sınıfı test etmek için hiçbir altyapıya (DB, HTTP, dosya) ihtiyacımız yok,
/// bu yüzden testleri milisaniyeler içinde ve deterministik olarak çalışır.
/// </summary>
public static class DiscountPolicy
{
    /// <summary>Kampanya eşiği: bu tutarın üzerindeki sepetler indirim alır.</summary>
    public const decimal Threshold = 1_000m;

    /// <summary>Eşiği geçen sepetlere uygulanan indirim oranı.</summary>
    public const decimal Rate = 0.10m;

    /// <summary>
    /// Sepet tutarına göre indirim miktarını hesaplar.
    /// Kural: 1000 TL ve üzeri sepetlerde %10 indirim; altında indirim yok.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Tutar negatifse fırlatılır.</exception>
    public static decimal CalculateDiscount(decimal subtotal)
    {
        // Geçersiz durumu SESSİZCE düzeltmek yerine açıkça hata veriyoruz.
        // Böylece "negatif sepet" senaryosu testte gözlemlenebilir bir davranışa dönüşür.
        if (subtotal < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subtotal), subtotal, "Sepet tutarı negatif olamaz.");
        }

        // Sınır (boundary) burada: tam olarak 1000 TL indirim ALIR.
        // Testlerde 999.99 / 1000.00 / 1000.01 üçlüsünü ayrıca doğruluyoruz.
        return subtotal >= Threshold
            ? decimal.Round(subtotal * Rate, 2, MidpointRounding.AwayFromZero)
            : 0m;
    }
}
