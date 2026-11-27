using FluentAssertions;
using M06.BestPractices;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 03 — "Kırılgan ve mantık yüklü testleri tanı"
///
/// KIRILGAN (brittle)     : iç yapıya bağlanmış test. Refactoring = yanlış alarm.
/// MANTIK YÜKLÜ (logic-heavy): döngü/dal/hesap içeren test.
///                             Testin kendisi test edilmesi gereken bir algoritmaya dönüşür.
///
/// Her ikisinin de panzehiri aynı: AÇIK ÖRNEKLER ve VERİ ODAKLI SATIRLAR.
/// </summary>
public class BrittleAndLogicHeavyTests
{
    [Fact]
    public void GOOD_AssertsBehaviourThroughPublicApi()
    {
        // ✅ Yalnızca genel davranışı kullanıyoruz.
        // Sepetin içinde List mi, Dictionary mi olduğu bizi ilgilendirmiyor.
        var basket = new ShoppingBasket();

        basket.Add("KLAVYE-01", 1);
        basket.Add("KLAVYE-01", 2);
        basket.Add("MOUSE-01", 1);

        basket.QuantityOf("KLAVYE-01").Should().Be(3);
        basket.DistinctItemCount.Should().Be(2);
        basket.TotalQuantity.Should().Be(4);
    }

    [Fact]
    public void GOOD_ExplicitExamplesInsteadOfComputedExpectations()
    {
        // ✅ Beklenen değer SABİT yazılmış. Testi okuyan kişi doğruluğunu
        //    kafadan doğrulayabilir. "Kod hem üretiyor hem doğruluyor" tuzağı yok.
        LoyaltyPointsCalculator.Calculate(1_000m, MemberTier.Silver, false)
            .Should().Be(125);
    }

    [Fact]
    public void BAD_LogicHeavyTest_ReimplementsTheProductionAlgorithm()
    {
        // ❌ Bu test, üretim kodunun MANTIĞINI kopyalıyor.
        //    Aynı hatayı iki yerde yaparsanız test yeşil kalır ve hiçbir şey yakalamaz.
        //    Ayrıca döngü/dal içerdiği için testin kendisi hataya açık.
        foreach (var tier in Enum.GetValues<MemberTier>())
        {
            var multiplier = tier switch
            {
                MemberTier.Gold => 1.50m,
                MemberTier.Silver => 1.25m,
                _ => 1.00m,
            };

            var expected = (int)((int)(1_000m / 10m) * multiplier);

            LoyaltyPointsCalculator.Calculate(1_000m, tier, false).Should().Be(expected);
        }

        // DERS: Yukarıdaki döngünün yerine [Theory] + [InlineData] kullanın.
        //       Bkz. FourQualitiesTests.Calculate_CoversEveryMeaningfulBranch.
    }

    [Theory]
    [InlineData(MemberTier.Standard, 100)]
    [InlineData(MemberTier.Silver, 125)]
    [InlineData(MemberTier.Gold, 150)]
    public void GOOD_TheSameCoverageWithoutAnyLogicInTheTest(MemberTier tier, int expected)
    {
        // ✅ Aynı kapsam, sıfır mantık. Hangi satırın kırıldığını da anında görürsünüz.
        LoyaltyPointsCalculator.Calculate(1_000m, tier, false).Should().Be(expected);
    }
}
