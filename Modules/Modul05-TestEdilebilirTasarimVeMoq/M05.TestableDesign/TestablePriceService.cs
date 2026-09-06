namespace M05.TestableDesign;

/// <summary>
/// KONU 02 — "Soyutlama ve DI dikiş yeri yaratır" (İYİ ÖRNEK)
///
/// <see cref="Legacy.HardToTestPriceService"/> ile aynı işi yapar; ama:
///   ✅ zaman TimeProvider ile enjekte edilir,
///   ✅ rastgelelik dışarıdan verilen bir tohum/fonksiyondur,
///   ✅ hiçbir çıktı sınıfın içinde "kaybolmaz".
///
/// Sonuç: sınıfı test etmek için MOCK'a bile gerek yok — sadece
/// FakeTimeProvider ve sabit bir jitter fonksiyonu yeterli.
/// EN İYİ TASARIM, EN AZ TAKLİT GEREKTİRENDİR.
/// </summary>
public sealed class TestablePriceService(TimeProvider timeProvider, Func<int> jitterFactory)
{
    /// <summary>Jitter olmadan kullanmak isteyenler için pratik kurucu.</summary>
    public TestablePriceService(TimeProvider timeProvider) : this(timeProvider, () => 0) { }

    /// <summary>Gece tarifesinin başladığı saat (dahil).</summary>
    public const int NightStartHour = 22;

    /// <summary>Gece tarifesinin bittiği saat (hariç).</summary>
    public const int NightEndHour = 6;

    public decimal CalculateNightDiscountPrice(decimal basePrice)
    {
        var hour = timeProvider.GetUtcNow().Hour;
        var isNight = hour >= NightStartHour || hour < NightEndHour;

        return isNight
            ? decimal.Round(basePrice * 0.8m - jitterFactory(), 2, MidpointRounding.AwayFromZero)
            : basePrice;
    }
}
