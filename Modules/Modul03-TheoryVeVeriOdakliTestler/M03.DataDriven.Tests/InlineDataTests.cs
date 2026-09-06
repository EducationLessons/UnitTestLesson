using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 02 — "InlineData küçük örnekleri yerinde tutar"
///
/// Avantaj: veri testin hemen yanında, okuması kolay.
/// Sınır: yalnızca DERLEME ZAMANI SABİTLERİ kullanılabilir
/// (int, string, bool, enum, typeof(...)). Karmaşık nesneler için MemberData/ClassData.
/// </summary>
public class InlineDataTests
{
    [Theory]
    // Sınırların etrafını özellikle örnekliyoruz: 1 kg dahil, 1.01 kg hariç.
    [InlineData(1.0, 30)]   // ilk kilo taban ücrete dahil
    [InlineData(1.01, 32)]  // tavana yuvarlanır → 2 kg → +1 kg ek ücret
    [InlineData(2.0, 32)]
    [InlineData(5.0, 38)]   // 30 + 4 * 2
    public void Calculate_Local_AddsPerKiloFeeAfterFirstKilo(double weightKg, decimal expected)
    {
        var fee = ShippingCalculator.Calculate(orderTotal: 100m, weightKg, ShippingZone.Local);

        Assert.Equal(expected, fee);
    }

    [Theory]
    [InlineData(1_999.99, false)] // eşiğin hemen altı → ücretli
    [InlineData(2_000.00, true)]  // eşik dahil → bedava
    [InlineData(5_000.00, true)]
    public void Calculate_Domestic_AppliesFreeShippingAtThreshold(decimal orderTotal, bool expectFree)
    {
        var fee = ShippingCalculator.Calculate(orderTotal, weightKg: 3, ShippingZone.Domestic);

        Assert.Equal(expectFree, fee == 0m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("kisa")]
    public void Evaluate_WithMissingOrShortPassword_IsWeak(string? password)
    {
        // null'ı InlineData ile geçebilmek için parametre nullable olmalı.
        Assert.Equal(PasswordStrength.Weak, PasswordPolicy.Evaluate(password));
    }
}
