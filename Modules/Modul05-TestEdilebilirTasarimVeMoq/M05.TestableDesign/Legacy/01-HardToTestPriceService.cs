namespace M05.TestableDesign.Legacy;

/// <summary>
/// KONU 01 — "Bağımlılıklar test maliyetini belirler" (KÖTÜ ÖRNEK)
///
/// Bu sınıf neden test edilemez?
///   ❌ DateTime.UtcNow   → zaman gizli bir bağımlılık; saati kuramayız.
///   ❌ Console.WriteLine → çıktıyı yakalayamayız.
///
/// Bunların ortak adı: GİZLİ BAĞIMLILIK. Constructor'a bakınca göremezsiniz.
/// Karşılaştırma için <see cref="TestablePriceService"/> sınıfına bakın.
/// </summary>
public sealed class HardToTestPriceService
{
    public decimal CalculateNightDiscountPrice(decimal basePrice)
    {
        // Gizli bağımlılık #1: sistem saati.
        var hour = DateTime.UtcNow.Hour;

        // Gizli bağımlılık #2: konsol.
        Console.WriteLine($"Gece indirimi hesaplanıyor: saat {hour}");

        return hour is >= 22 or < 6
            ? basePrice * 0.8m
            : basePrice;
    }
}
