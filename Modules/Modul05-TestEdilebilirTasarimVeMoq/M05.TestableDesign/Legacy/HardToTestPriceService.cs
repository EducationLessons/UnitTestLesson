namespace M05.TestableDesign.Legacy;

/// <summary>
/// KONU 01 — "Bağımlılıklar test maliyetini belirler" (KÖTÜ ÖRNEK)
///
/// Bu sınıf neden test edilemez?
///   ❌ DateTime.UtcNow      → zaman gizli bir bağımlılık; kampanya saatini kuramayız.
///   ❌ new HttpClient()     → ağ bağımlılığı sınıfın İÇİNDE yaratılıyor, değiştirilemez.
///   ❌ static Random        → deterministik değil.
///   ❌ Console.WriteLine    → çıktıyı yakalayamayız.
///
/// Bunların ortak adı: GİZLİ BAĞIMLILIK. Constructor'a bakınca göremezsiniz.
/// Karşılaştırma için <see cref="TestablePriceService"/> sınıfına bakın.
/// </summary>
public sealed class HardToTestPriceService
{
    private static readonly Random Random = new();

    public decimal CalculateNightDiscountPrice(decimal basePrice)
    {
        // Gizli bağımlılık #1: sistem saati.
        var hour = DateTime.UtcNow.Hour;

        // Gizli bağımlılık #2: rastgelelik.
        var jitter = Random.Next(0, 5);

        // Gizli bağımlılık #3: konsol.
        Console.WriteLine($"Gece indirimi hesaplanıyor: saat {hour}");

        return hour is >= 22 or < 6
            ? basePrice * 0.8m - jitter
            : basePrice;
    }
}
