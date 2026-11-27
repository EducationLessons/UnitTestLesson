using M01.Foundations.Domain;

namespace M01.Foundations.Tests.Unit;

/// <summary>
/// "Küçük kapsam" demek "tek metot" demek DEĞİLDİR.
/// Aşağıdaki testler Cart + CartLine + DiscountPolicy üçlüsünü birlikte çalıştırır;
/// yine de unit testtir, çünkü hiçbir SÜREÇ DIŞI (out-of-process) sınır geçilmiyor.
/// </summary>
[Trait("Kapsam", "Unit")]
public class CartTests
{
    [Fact]
    public void Subtotal_WithMultipleLines_SumsLineTotals()
    {
        var cart = new Cart();
        cart.Add(new CartLine("KLAVYE-01", UnitPrice: 750m, Quantity: 1));
        cart.Add(new CartLine("MOUSE-01", UnitPrice: 125m, Quantity: 2));

        Assert.Equal(1_000m, cart.Subtotal());
    }

    [Fact]
    public void Add_WhenSameProductCodeAddedTwice_MergesQuantities()
    {
        var cart = new Cart();
        cart.Add(new CartLine("KLAVYE-01", 750m, 1));
        cart.Add(new CartLine("KLAVYE-01", 750m, 2));

        // Gözlemlenebilir davranış: tek satır, 3 adet.
        var line = Assert.Single(cart.Lines);
        Assert.Equal(3, line.Quantity);
    }

    [Fact]
    public void Total_WhenSubtotalReachesThreshold_SubtractsDiscount()
    {
        var cart = new Cart();
        cart.Add(new CartLine("MONITOR-27", 2_000m, 1));

        // 2000 - (2000 * %10) = 1800
        Assert.Equal(1_800m, cart.Total());
    }

    [Fact]
    public void Add_WithNonPositiveQuantity_Throws()
    {
        var cart = new Cart();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => cart.Add(new CartLine("KLAVYE-01", 750m, 0)));
    }
}
