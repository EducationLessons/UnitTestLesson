using FluentAssertions;
using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Orders;
using M12.Clean.Domain.Products;
using M12.Clean.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace M12.Clean.Integration.Tests;

/// <summary>
/// ZENGİN MODELİN KALICILIK TESTİ.
/// Private setter, private constructor ve _lines alanı EF Core eşlemesine güvenir.
/// Eşleme yanlışsa unit testler YEŞİL kalır ama veri kaybolur; bunu yalnızca gerçek
/// bir veritabanına yazıp tekrar okuyarak yakalarız.
/// </summary>
public sealed class OrderPersistenceTests(CleanApiFactory factory) : IClassFixture<CleanApiFactory>, IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Order_RoundTripsThroughEfCore_WithLinesAndTotals()
    {
        int orderId;
        await using (var db = factory.CreateDbContext())
        {
            var customer = await db.Customers.SingleAsync(c => c.Id == 2);
            var keyboard = await db.Products.SingleAsync(p => p.Id == 10);
            var order = Order.Place(customer, [(keyboard, 2)], factory.Clock.GetUtcNow());
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            orderId = order.Id;
        }

        // Yeni bir bağlam: değişiklik izleyicideki (change tracker) nesneler değil, veritabanı okunur.
        await using (var db = factory.CreateDbContext())
        {
            var loaded = await db.Orders.SingleAsync(o => o.Id == orderId);

            loaded.Lines.Should().ContainSingle()
                .Which.Should().BeEquivalentTo(new { ProductId = 10, Quantity = 2, UnitPrice = 400m });
            loaded.Total.Should().Be(720m);
            loaded.Status.Should().Be(OrderStatus.Pending);
            loaded.CreatedAt.Should().Be(factory.Clock.GetUtcNow());
        }
    }
}
