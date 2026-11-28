using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 03 — "MemberData zengin veriyi yeniden kullanır"
///
/// MemberData; static bir PROPERTY, FIELD veya METOT'tan satır üretir.
/// • Karmaşık nesneler taşıyabilir.
/// • Veriyi programatik olarak üretebilir.
/// • Farklı test sınıfları arasında paylaşılabilir (MemberType ile).
///
/// KURAL: veri üretimi DETERMİNİSTİK olmalı. Rastgelelik eklerseniz
/// kırılan testi bir daha asla aynı şekilde üretemezsiniz.
/// </summary>
public class MemberDataTests
{
    /// <summary>Static property'den veri: en yaygın kullanım.</summary>
    public static TheoryData<decimal, double, ShippingZone, decimal> ShippingCases => new()
    {
        // sepetTutari, agirlik, bolge, beklenenUcret
        { 100m, 1.0, ShippingZone.Local, 30m },
        { 100m, 3.0, ShippingZone.Domestic, 70m },      // 60 + 2 * 5
        { 3_000m, 3.0, ShippingZone.Domestic, 0m },     // bedava kargo
        { 3_000m, 3.0, ShippingZone.International, 290m }, // yurt dışında bedava yok
    };
 
    [Theory]
    [MemberData(nameof(ShippingCases))]
    public void Calculate_MatchesTariffTable(
        decimal orderTotal, double weightKg, ShippingZone zone, decimal expected)
    {
        Assert.Equal(expected, ShippingCalculator.Calculate(orderTotal, weightKg, zone));
    }

    /// <summary>Metottan veri: parametre alabildiği için programatik üretim yapılabilir.</summary>
    public static IEnumerable<object[]> WeightsFor(ShippingZone zone)
    {
        foreach (var kilos in new[] { 1.0, 2.0, 3.0, 4.0 })
        {
            yield return [zone, kilos];
        }
    }

    [Theory]
    [MemberData(nameof(WeightsFor), ShippingZone.Domestic)]
    public void Calculate_FeeGrowsMonotonicallyWithWeight(ShippingZone zone, double weightKg)
    {
        var fee = ShippingCalculator.Calculate(100m, weightKg, zone);
        var lighterFee = ShippingCalculator.Calculate(100m, weightKg - 0.5, zone);

        // Kural: ağırlık arttıkça ücret AZALMAZ.
        Assert.True(fee >= lighterFee, $"{weightKg} kg için ücret {fee}, daha hafifi {lighterFee}.");
    }

    /// <summary>Paylaşılan veri kaynağı: başka bir sınıftan MemberType ile çağrılır.</summary>
    [Theory]
    [MemberData(nameof(SharedPasswordData.StrongPasswords), MemberType = typeof(SharedPasswordData))]
    public void Evaluate_WithSharedData_ReturnsStrong(string password)
    {
        Assert.Equal(PasswordStrength.Strong, PasswordPolicy.Evaluate(password));
    }
}

/// <summary>
/// Birden fazla test sınıfının kullanabildiği ortak veri kaynağı.
/// Bu tür yardımcıları odaklı tutun; "her şeyin çöplüğü" olmasın.
/// </summary>
public static class SharedPasswordData
{
    public static TheoryData<string> StrongPasswords =>
    [
        "Sifre123!Guclu",
        "A1b2C3d4!e5F6",
        "Uzun-Parola-2026!",
    ];
}
