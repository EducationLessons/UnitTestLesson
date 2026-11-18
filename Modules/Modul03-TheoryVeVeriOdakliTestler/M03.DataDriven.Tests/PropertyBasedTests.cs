using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 10 — "Özellik tabanlı (property-based) test girdi uzayını tarar"
///
/// Örnek tabanlı testte "3 → III" dersiniz.
/// Özellik tabanlı testte ise bir DEĞİŞMEZ (invariant) söylersiniz:
///   "Her geçerli n için Parse(ToRoman(n)) == n olmalıdır."
/// ve üretici (generator) sizin yerinize yüzlerce durumu dener.
///
/// Gerçek projelerde FsCheck veya CsCheck kullanılır; ikisi de hata bulunca
/// EN KÜÇÜK karşı örneğe indirger (shrinking).
/// Burada bağımlılık eklemeden fikri gösteriyoruz.
///
/// KRİTİK DETAY: tohum (seed) SABİT verilir. Aksi halde test bugün geçer,
/// yarın kırılır ve aynı senaryoyu bir daha üretemezsiniz.
/// </summary>
public class PropertyBasedTests
{
    private const int Seed = 20260314;

    [Fact]
    public void ToRomanThenParse_IsRoundTripForEveryValidNumber()
    {
        // Değişmez #1: dönüşüm gidiş-dönüş (round-trip) kayıpsızdır.
        // Tüm geçerli uzayı (1..3999) tarayabildiğimiz için burada TAM tarama yapıyoruz.
        foreach (var value in Enumerable.Range(1, 3_999))
        {
            var roman = RomanNumeral.ToRoman(value);
            Assert.Equal(value, RomanNumeral.Parse(roman));
        }
    }

    [Fact]
    public void ToRoman_PreservesOrdering()
    {
        // Değişmez #2: a < b ise ToRoman(a) her zaman ToRoman(b)'den ÖNCE gelir
        // (Roma rakamının sayısal değeri açısından).
        var random = new Random(Seed);

        for (var i = 0; i < 500; i++)
        {
            var a = random.Next(1, 4_000);
            var b = random.Next(1, 4_000);

            var comparison = RomanNumeral.Parse(RomanNumeral.ToRoman(a))
                .CompareTo(RomanNumeral.Parse(RomanNumeral.ToRoman(b)));

            Assert.Equal(Math.Sign(a.CompareTo(b)), Math.Sign(comparison));
        }
    }

    [Fact]
    public void ToRoman_OnlyUsesValidSymbols()
    {
        // Değişmez #3: çıktı yalnızca geçerli sembollerden oluşur.
        var random = new Random(Seed);

        for (var i = 0; i < 500; i++)
        {
            var roman = RomanNumeral.ToRoman(random.Next(1, 4_000));
            Assert.Matches("^[MDCLXVI]+$", roman);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4_000)]
    [InlineData(-5)]
    public void ToRoman_OutsideSupportedRange_Throws(int value)
    {
        // Özellik testleri geniş kuralları korur; SINIRLARI ise örnekle test edin.
        Assert.Throws<ArgumentOutOfRangeException>(() => RomanNumeral.ToRoman(value));
    }
}
