using FluentAssertions;
using M12.Clean.Domain.Common;
using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Orders;
using M12.Clean.Domain.Products;

namespace M12.Clean.Unit.Tests;

/// <summary>Order.Place — aggregate'in tüm "sipariş ver" kurallarını kendisi uyguladığını doğrular.</summary>
public sealed class OrderPlaceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly Customer Regular = new("Ayşe", "ayse@ornek.com", isVip: false, id: 1);
    private static readonly Customer Vip = new("Mehmet", "mehmet@ornek.com", isVip: true, id: 2);

    [Fact]
    public void Place_ForVipCustomer_CalculatesTotals()
    {
        var keyboard = new Product("Klavye", 400m, stock: 5, id: 10);

        var order = Order.Place(Vip, [(keyboard, 2)], Now);

        order.Total.Should().Be(720m);
        order.Status.Should().Be(OrderStatus.Pending);
        order.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void Place_DecreasesStockOfEveryProduct()
    {
        var keyboard = new Product("Klavye", 400m, stock: 5, id: 10);
        var mouse = new Product("Mouse", 150m, stock: 5, id: 20);

        Order.Place(Regular, [(keyboard, 2), (mouse, 1)], Now);

        keyboard.Stock.Should().Be(3);
        mouse.Stock.Should().Be(4);
    }

    [Fact]
    public void Place_WithoutLines_Throws()
    {
        var act = () => Order.Place(Regular, [], Now);

        act.Should().Throw<DomainException>().WithMessage("*en az bir satır*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Place_WithInvalidQuantity_Throws_AndDoesNotTouchStock(int quantity)
    {
        var keyboard = new Product("Klavye", 400m, stock: 20, id: 10);

        var act = () => Order.Place(Regular, [(keyboard, quantity)], Now);

        act.Should().Throw<DomainException>();
        keyboard.Stock.Should().Be(20);
    }

    [Fact]
    public void Place_WhenStockIsInsufficient_Throws()
    {
        var keyboard = new Product("Klavye", 400m, stock: 1, id: 10);

        var act = () => Order.Place(Regular, [(keyboard, 2)], Now);

        act.Should().Throw<DomainException>().WithMessage("*yeterli stok yok*");
    }
}
