using FluentAssertions;
using M12.Clean.Domain.Orders;

namespace M12.Clean.Unit.Tests;

/// <summary>
/// SAF FONKSİYON TESTİ — fiyatlandırma kurallarının tamamı tek bir Theory tablosunda.
/// Karşılaştırın: Modül 11'de aynı kurallar için her test 6 bağımlılıklı OrderService kuruyordu.
/// </summary>
public sealed class PricingPolicyTests
{
    [Theory]
    //          ara toplam, VIP,   indirim, kargo, toplam
    [InlineData(800,        true,  80,      0,     720)] // VIP %10, 500 üstü kargo bedava
    [InlineData(800,        false, 0,       0,     800)]
    [InlineData(300,        false, 0,       50,    350)] // 500 altı kargo 50 TL
    [InlineData(500,        false, 0,       0,     500)] // sınır: 500 dahil bedava
    [InlineData(550,        true,  55,      50,    545)] // indirim sonrası 495 → kargo eklenir
    public void Calculate_AppliesDiscountAndShippingRules(
        decimal subtotal, bool isVip, decimal discount, decimal shipping, decimal total)
    {
        var totals = PricingPolicy.Calculate(subtotal, isVip);

        totals.Should().Be(new OrderTotals(subtotal, discount, shipping, total));
    }
}
