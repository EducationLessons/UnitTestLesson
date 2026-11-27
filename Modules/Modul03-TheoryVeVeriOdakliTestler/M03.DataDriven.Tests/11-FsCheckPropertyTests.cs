using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 10 (devam) — Aynı fikir, GERÇEK kütüphaneyle: FsCheck.
///
/// Önce 10-PropertyBasedTests.cs'teki EL YAPIMI hâli inceleyin: Random + döngü + Assert.
/// Mekanizmayı anladıktan sonra kütüphane size üç şey kazandırır:
///   1) ÜRETİCİLER (generator): "1..3999 arası tamsayı" gibi uzayları tek satırda tanımlarsınız.
///   2) KÜÇÜLTME (shrinking): hata bulununca girdiyi otomatik olarak EN KÜÇÜK karşı örneğe indirir.
///      523 yerine "100" görmek, hatanın sınırını anında gösterir.
///   3) TEKRARLANABİLİRLİK: başarısız koşu bir tohum (seed) yazdırır;
///      [Property(Replay = "...")] ile aynı senaryo birebir yeniden üretilir.
///
/// Kural aynı kalır: geniş kuralları ÖZELLİKLE, bilinen sınırları ÖRNEKLE test edin.
/// CsCheck karşılığı için bkz. 12-CsCheckPropertyTests.cs.
/// </summary>
public class FsCheckPropertyTests
{
    /// <summary>Geçerli Roma rakamı uzayı: 1..3999.</summary>
    private static Arbitrary<int> ValidRomanRange() => Gen.Choose(1, 3_999).ToArbitrary();

    [Property(MaxTest = 500)]
    public Property ToRomanThenParse_IsRoundTrip() =>
        // Değişmez: Parse(ToRoman(n)) == n — FsCheck 500 farklı n dener.
        Prop.ForAll(ValidRomanRange(), n => RomanNumeral.Parse(RomanNumeral.ToRoman(n)) == n);

    [Property(MaxTest = 500)]
    public Property ToRoman_OnlyUsesValidSymbols() =>
        Prop.ForAll(ValidRomanRange(), n => RomanNumeral.ToRoman(n).All(c => "MDCLXVI".Contains(c)));

    [Fact]
    public void WrongProperty_IsShrunkToMinimalCounterexample()
    {
        // Kasıtlı olarak YANLIŞ bir özellik: "her n için n < 100".
        // FsCheck önce rastgele büyük bir karşı örnek bulur (ör. 523),
        // sonra onu adım adım küçültür ve sınırın TAM KENDİSİNİ raporlar: 100.
        //
        // DİKKAT: Gen.Choose(...).ToArbitrary() tek başına KÜÇÜLTÜCÜ (shrinker) içermez.
        // Küçültme için üreticiyi, int'in varsayılan küçültücüsüyle birlikte veriyoruz.
        var intShrinker = ArbMap.Default.ArbFor<int>();
        var arbitrary = Arb.From(Gen.Choose(0, 1_000), n => intShrinker.Shrinker(n));
        var wrongProperty = Prop.ForAll(arbitrary, (int n) => n < 100);

        var exception = Assert.ThrowsAny<Exception>(
            () => Check.One(Config.QuickThrowOnFailure, wrongProperty));

        // Hata mesajı hem orijinal hem de küçültülmüş (Shrunk) örneği içerir.
        Assert.Contains("Shrunk", exception.Message);
        Assert.Matches(@"Shrunk:\s*100\b", exception.Message);
    }
}
