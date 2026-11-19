using FluentAssertions;
using M06.BestPractices;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 06–07 — "Kapsam yanıltabilir" ve "Mutasyon testi testleri test eder"
///
/// KAPSAM (coverage) ne söyler?  → "Bu satır ÇALIŞTIRILDI."
/// Ne söylemez?                  → "Bu satırın SONUCU doğrulandı."
///
/// Aşağıdaki iki test AYNI satırları çalıştırır (aynı kapsam yüzdesi),
/// ama koruma güçleri arasında dağlar kadar fark vardır.
///
/// MUTASYON TESTİ bu farkı ölçer: Stryker.NET üretim kodunuza küçük hatalar
/// (mutant) enjekte eder ve süitinizin bunları yakalayıp yakalamadığına bakar.
///   • Öldürülen (killed) mutant → bir test kırıldı, iyi.
///   • Hayatta kalan (survived)  → assert veya senaryo eksiği var.
///
/// Çalıştırmak için:
///   dotnet tool install -g dotnet-stryker
///   dotnet stryker --project M06.BestPractices.csproj
/// </summary>
public class CoverageAndMutationTests
{
    [Fact]
    public void BAD_HighCoverage_ZeroProtection()
    {
        // ❌ Bu test tüm dalları ÇALIŞTIRIR (kapsam yükselir)
        //    ama SONUCU doğrulamaz. Hesap tamamen bozulsa bile geçer.
        LoyaltyPointsCalculator.Calculate(50m, MemberTier.Standard, false);
        LoyaltyPointsCalculator.Calculate(1_000m, MemberTier.Silver, false);
        LoyaltyPointsCalculator.Calculate(1_000m, MemberTier.Gold, true);
        LoyaltyPointsCalculator.Calculate(100_000m, MemberTier.Gold, true);

        // Tek assert: "patlamadı". Mutasyon testinde bu testin ÖLDÜRDÜĞÜ mutant sayısı ≈ 0.
        true.Should().BeTrue();
    }

    [Theory]
    // ✅ Aynı satırlar, ama her biri için BEKLENEN SONUÇ yazılı.
    //    Üretim kodundaki < işareti <= yapılırsa 100.00 satırı kırılır → mutant ölür.
    [InlineData(99.99, MemberTier.Standard, false, 0)]
    [InlineData(100.00, MemberTier.Standard, false, 10)]
    //    Silver çarpanı 1.25 → 1.20 yapılırsa bu satır kırılır → mutant ölür.
    [InlineData(1_000, MemberTier.Silver, false, 125)]
    //    Kampanya çarpanı 2 → 3 yapılırsa bu satır kırılır → mutant ölür.
    [InlineData(1_000, MemberTier.Gold, true, 300)]
    //    Math.Min → Math.Max yapılırsa bu satır kırılır → mutant ölür.
    [InlineData(100_000, MemberTier.Gold, true, 5_000)]
    public void GOOD_SameCoverage_StrongProtection(
        decimal amountSpent, MemberTier tier, bool isCampaignDay, int expected)
    {
        LoyaltyPointsCalculator.Calculate(amountSpent, tier, isCampaignDay)
            .Should().Be(expected);
    }

    [Fact]
    public void BoundaryTriplet_IsTheCheapestWayToKillOffByOneMutants()
    {
        // Sınır üçlüsü: eşiğin ALTI, TAM ÜSTÜ, ÜSTÜ.
        // "Off-by-one" hatalarını yakalamanın en ucuz yolu budur.
        LoyaltyPointsCalculator.Calculate(99.99m, MemberTier.Standard, false).Should().Be(0);
        LoyaltyPointsCalculator.Calculate(100m, MemberTier.Standard, false).Should().Be(10);
        LoyaltyPointsCalculator.Calculate(100.01m, MemberTier.Standard, false).Should().Be(10);
    }
}
