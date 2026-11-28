using FluentAssertions;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 1 — REGRESYON KORUMASI (Regression protection)
/// Test edilen kod: aynı klasördeki 01-PointsCalculator.cs
///
/// Soru: "Kod bozulursa bu test KIRILIR MI?"
///
/// Bir testin koruması üç şeyle artar:
///   • çalıştırdığı kod miktarı,
///   • o kodun iş açısından önemi (iş kuralı, getter'dan değerlidir),
///   • SINIRLARI ve DALLARI örneklemesi.
///
/// Kanıt: PointsCalculator doğru sürüm, BuggyPointsCalculator eşik kontrolü
/// yanlış yazılmış sürüm. Zayıf test ikisini ayırt edemez; güçlü test eder.
/// </summary>
public class RegressionProtectionTests
{
    [Fact]
    public void BAD_HappyPathOnly_CannotTellBuggyCodeFromCorrectCode()
    {
        // ❌ ZAYIF KORUMA: yalnızca "ortadan" bir değer deniyor.
        //    Doğru kod da hatalı kod da 100 puan döndürüyor.
        //    Yani hata üretime çıksa bile bu test YEŞİL kalırdı.
        PointsCalculator.Calculate(1_000m).Should().Be(100);
        BuggyPointsCalculator.Calculate(1_000m).Should().Be(100);
    }

    [Fact]
    public void BAD_TrivialTest_ProtectsNoBusinessRule()
    {
        // ❌ ZAYIF KORUMA: bir sabiti kendisiyle karşılaştırıyor.
        //    Hesaplama mantığının tamamı silinse bile bu test geçer.
        PointsCalculator.MinimumSpend.Should().Be(100m);
    }

    [Fact]
    public void GOOD_BoundaryExample_CatchesTheBug()
    {
        // ✅ GÜÇLÜ KORUMA: tam SINIR değerini (100 TL) örnekliyoruz.
        //    Doğru kod 10 puan verir; hatalı kod 0 verir → test kırılır, hata yakalanır.
        PointsCalculator.Calculate(100m).Should().Be(10);
        BuggyPointsCalculator.Calculate(100m)
            .Should().Be(0, "hatalı sürüm sınırdaki müşteriyi puansız bırakıyor");
    }

    [Theory]
    [InlineData(99.99, 0)]    // sınırın hemen altı
    [InlineData(100.00, 10)]  // sınırın kendisi
    [InlineData(100.01, 10)]  // sınırın hemen üstü
    public void GOOD_BothSidesOfTheBoundary_AreSampled(decimal amountSpent, int expected)
    {
        // ✅ Sınırın iki yanı + kendisi: eşik karşılaştırmasındaki her yazım hatası yakalanır.
        PointsCalculator.Calculate(amountSpent).Should().Be(expected);
    }
}
