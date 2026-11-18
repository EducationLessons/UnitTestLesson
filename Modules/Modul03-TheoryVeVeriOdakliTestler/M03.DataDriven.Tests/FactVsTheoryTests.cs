using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 01 — "Fact ve Theory farklı senaryolara hizmet eder"
///
///   [Fact]   : TEK, sabit bir örnek. Dışarıdan veri almaz.
///   [Theory] : AYNI davranışın ÇOK sayıda girdiyle doğrulanması.
///
/// Önemli: bir Theory, veri satırlarından HERHANGİ BİRİ kuralı bozarsa kırılır.
/// xUnit her satırı ayrı bir test olarak raporlar — bu yüzden hangi satırın
/// kırıldığını hemen görürsünüz.
/// </summary>
public class FactVsTheoryTests
{
    [Fact]
    public void Calculate_ForTypicalLocalOrder_ReturnsBaseFee()
    {
        // Tek, temsili örnek → Fact yeterli.
        var fee = ShippingCalculator.Calculate(orderTotal: 500m, weightKg: 0.8, ShippingZone.Local);

        Assert.Equal(30m, fee);
    }

    [Theory]
    [InlineData(ShippingZone.Local, 30)]
    [InlineData(ShippingZone.Domestic, 60)]
    [InlineData(ShippingZone.International, 250)]
    public void Calculate_ForOneKiloOrLess_ReturnsZoneBaseFee(ShippingZone zone, int expected)
    {
        // Aynı KURAL, üç farklı girdi → Theory.
        var fee = ShippingCalculator.Calculate(orderTotal: 500m, weightKg: 1.0, zone);

        Assert.Equal(expected, fee);
    }
}
