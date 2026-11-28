using FluentAssertions;
using M12.Clean.Domain.Common;
using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Orders;
using M12.Clean.Domain.Products;

namespace M12.Clean.Unit.Tests;

/// <summary>
/// Order.Cancel — "şimdi" parametre olarak geldiği için 24 saat sınırını DAKİKASI DAKİKASINA test ederiz.
/// Modül 11'de aynı kural DateTime.UtcNow'a bağlıydı ve sınır test edilemiyordu.
/// </summary>
public sealed class OrderCancelTests
{
    private static readonly DateTimeOffset PlacedAt = new(2026, 3, 14, 9, 0, 0, TimeSpan.Zero);
    private readonly Product _keyboard = new("Klavye", 400m, stock: 5, id: 10);
    private readonly Order _order;

    public OrderCancelTests()
    {
        var customer = new Customer("Ayşe", "ayse@ornek.com", isVip: false, id: 1);
        _order = Order.Place(customer, [(_keyboard, 2)], PlacedAt);
    }

    [Fact]
    public void Cancel_WithinWindow_CancelsAndRestoresStock()
    {
        _order.Cancel(PlacedAt.AddHours(1), [_keyboard]);

        _order.Status.Should().Be(OrderStatus.Cancelled);
        _keyboard.Stock.Should().Be(5);
    }

    [Fact]
    public void Cancel_ExactlyAtTwentyFourHours_IsAllowed()
    {
        _order.Cancel(PlacedAt.AddHours(24), [_keyboard]);

        _order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_OneMinuteAfterTwentyFourHours_Throws()
    {
        var act = () => _order.Cancel(PlacedAt.AddHours(24).AddMinutes(1), [_keyboard]);

        act.Should().Throw<DomainException>().WithMessage("*24 saati*");
        _order.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public void Cancel_Twice_Throws()
    {
        _order.Cancel(PlacedAt.AddHours(1), [_keyboard]);

        var act = () => _order.Cancel(PlacedAt.AddHours(2), [_keyboard]);

        act.Should().Throw<DomainException>().WithMessage("*bekleyen*");
    }
}
