using FluentAssertions;
using M06.BestPractices;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 01–02 — "Dört nitelik" ve "Dengeyi kurmak"
///
/// Vladimir Khorikov'un çerçevesi (Unit Testing: Principles, Practices, and Patterns):
///
///   1. REGRESYON KORUMASI    → hata yakalama gücü
///   2. REFACTORING DAYANIKLILIĞI → iç yapı değişince YANLIŞ ALARM vermeme
///   3. HIZLI GERİ BİLDİRİM   → çalışma süresi
///   4. BAKIM KOLAYLIĞI       → okuma ve değiştirme maliyeti
///
/// Hiçbir test dördünü birden maksimize edemez.
///   • E2E testi        → 1 yüksek, 3 düşük
///   • Önemsiz unit test → 3 yüksek, 1 düşük ("getter'ı test etmek")
///   • Davranış odaklı unit test → domain mantığı için en iyi denge
///
/// Aşağıdaki testler bu dengeyi somutlaştırıyor.
/// </summary>
public class FourQualitiesTests
{
    [Theory]
    // Regresyon koruması: sınırları ve dalları örnekliyoruz.
    [InlineData(99.99, MemberTier.Standard, false, 0)]    // eşik altı
    [InlineData(100.00, MemberTier.Standard, false, 10)]  // eşik dahil
    [InlineData(1_000, MemberTier.Standard, false, 100)]
    [InlineData(1_000, MemberTier.Silver, false, 125)]    // %25 bonus
    [InlineData(1_000, MemberTier.Gold, false, 150)]      // %50 bonus
    [InlineData(1_000, MemberTier.Gold, true, 300)]       // kampanya x2
    [InlineData(100_000, MemberTier.Gold, true, 5_000)]   // üst sınır
    public void Calculate_CoversEveryMeaningfulBranch(
        decimal amountSpent, MemberTier tier, bool isCampaignDay, int expected)
    {
        // Bu test dört niteliğin DÖRDÜNDE de iyi:
        //   • güçlü regresyon koruması (tüm dallar + sınırlar),
        //   • refactoring'e dayanıklı (yalnızca genel API'yi kullanıyor),
        //   • milisaniyeler içinde çalışıyor,
        //   • tek bakışta okunuyor.
        LoyaltyPointsCalculator.Calculate(amountSpent, tier, isCampaignDay)
            .Should().Be(expected);
    }

    [Fact]
    public void TrivialTest_HasWeakProtection()
    {
        // ❌ DÜŞÜK DEĞERLİ TEST: hiçbir iş kuralını korumuyor.
        // Hızlı ve bakımı kolay ama REGRESYON KORUMASI neredeyse sıfır.
        // Bu tür testler süiti şişirir ve yanlış bir güven duygusu verir.
        LoyaltyPointsCalculator.MinimumSpend.Should().Be(100m);
    }

    [Fact]
    public void Calculate_WithNegativeAmount_Throws()
    {
        // Hata yolu da korunmaya değer bir davranıştır.
        var act = () => LoyaltyPointsCalculator.Calculate(-1m, MemberTier.Gold, false);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
