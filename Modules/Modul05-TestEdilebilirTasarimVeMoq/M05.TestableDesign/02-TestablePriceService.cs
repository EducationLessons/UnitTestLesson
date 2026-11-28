namespace M05.TestableDesign;

/// <summary>
/// KONU 02 — "Soyutlama ve DI dikiş yeri yaratır" (İYİ ÖRNEK)
///
/// <see cref="Legacy.HardToTestPriceService"/> ile aynı işi yapar; ama zaman
/// TimeProvider ile DIŞARIDAN verilir. Testte FakeTimeProvider yeterlidir,
/// MOCK'a bile gerek yoktur.
/// </summary>
public sealed class TestablePriceService(TimeProvider timeProvider)
{
    /// <summary>Gece tarifesinin başladığı saat (dahil).</summary>
    public const int NightStartHour = 22;

    /// <summary>Gece tarifesinin bittiği saat (hariç).</summary>
    public const int NightEndHour = 6;

    public decimal CalculateNightDiscountPrice(decimal basePrice)
    {
        var hour = timeProvider.GetUtcNow().Hour;
        var isNight = hour >= NightStartHour || hour < NightEndHour;

        return isNight ? basePrice * 0.8m : basePrice;
    }
}
