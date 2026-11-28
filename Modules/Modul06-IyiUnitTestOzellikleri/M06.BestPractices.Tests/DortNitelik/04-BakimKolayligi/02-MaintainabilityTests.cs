using FluentAssertions;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 4 — BAKIM KOLAYLIĞI (Maintainability)
/// Test edilen kod: aynı klasördeki 01-ShippingFeeCalculator.cs
///
/// Soru: "Bu test kırıldığında, onu yazmamış biri 30 saniyede anlayabilir mi?"
///
/// İki maliyet vardır:
///   • OKUMA maliyeti      → test kısa mı, adı ne anlatıyor, kaç davranışı deniyor?
///   • DEĞİŞTİRME maliyeti → kural değişince kaç testi elden geçirmek gerekiyor?
///
/// Aşağıda AYNI kurallar iki biçimde test edildi. İkisi de bugün yeşil;
/// fark, test KIRILDIĞI gün ortaya çıkar.
/// </summary>
public class MaintainabilityTests
{
    [Fact]
    public void BAD_Test1()
    {
        // ❌ BAKIMI ZOR:
        //    • Ad hiçbir şey söylemiyor: "Test1 kırıldı" → hangi kural bozuldu?
        //    • Dört farklı kural tek testte. İlk Should() patlarsa
        //      geri kalanların durumu GÖRÜNMEZ.
        //    • x, y, r1, r2... değişken adları niyeti gizliyor;
        //      30, 0, 50 sayılarının hangi kurala ait olduğu yazmıyor.
        var x = 499.99m;
        var y = 500m;
        var r1 = ShippingFeeCalculator.Calculate(x, false);
        var r2 = ShippingFeeCalculator.Calculate(y, false);
        var r3 = ShippingFeeCalculator.Calculate(x, true);
        var r4 = ShippingFeeCalculator.Calculate(y, true);
        r1.Should().Be(30m);
        r2.Should().Be(0m);
        r3.Should().Be(50m);
        r4.Should().Be(20m);
        var a = () => ShippingFeeCalculator.Calculate(-1m, false);
        a.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ✅ BAKIMI KOLAY: her test TEK kural, ad kuralı söylüyor,
    //    beklenen değer gözle doğrulanabiliyor.

    [Fact]
    public void GOOD_OrderBelowThreshold_PaysStandardFee()
    {
        var fee = ShippingFeeCalculator.Calculate(orderTotal: 499.99m, isExpress: false);

        fee.Should().Be(30m);
    }

    [Fact]
    public void GOOD_OrderAtThreshold_ShipsFree()
    {
        var fee = ShippingFeeCalculator.Calculate(orderTotal: 500m, isExpress: false);

        fee.Should().Be(0m);
    }

    [Theory]
    [InlineData(499.99, 50)] // 30 TL kargo + 20 TL hızlı teslimat
    [InlineData(500.00, 20)] // ücretsiz kargo + 20 TL hızlı teslimat
    public void GOOD_ExpressDelivery_AlwaysAddsTwentyLira(decimal orderTotal, decimal expectedFee)
    {
        var fee = ShippingFeeCalculator.Calculate(orderTotal, isExpress: true);

        fee.Should().Be(expectedFee);
    }

    [Fact]
    public void GOOD_NegativeOrderTotal_Throws()
    {
        var act = () => ShippingFeeCalculator.Calculate(orderTotal: -1m, isExpress: false);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
