using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using M11.Layered.Core.Dtos;
using M11.Layered.Core.Entities;
using M11.Layered.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace M11.Layered.Integration.Tests;

/// <summary>
/// INTEGRATION TEST — mock YOK. HTTP isteği gerçek controller, gerçek OrderService,
/// gerçek repository'ler ve gerçek (in-memory) SQLite veritabanından geçer.
///
/// Katmanlı mimaride iş kuralları servis + veritabanı ile iç içe olduğu için,
/// kuralların en GÜVENİLİR doğrulandığı yer çoğu zaman burasıdır.
/// </summary>
public sealed class OrdersApiTests(LayeredApiFactory factory) : IClassFixture<LayeredApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderRequest Request(int customerId, params (int ProductId, int Quantity)[] lines) =>
        new(customerId, lines.Select(l => new OrderLineRequest(l.ProductId, l.Quantity)).ToList());

    [Fact]
    public async Task PlaceOrder_ReturnsCreated_WithCalculatedTotals_AndPersistsStock()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Request(customerId: 2, (10, 2)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        order!.Total.Should().Be(720m); // 800 - %10 VIP, kargo bedava

        await using var db = factory.CreateDbContext();
        (await db.Products.SingleAsync(p => p.Id == 10)).Stock.Should().Be(3);
    }

    [Fact]
    public async Task PlaceOrder_WhenStockIsInsufficient_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Request(customerId: 1, (20, 2)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PlaceOrder_ForUnknownCustomer_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Request(customerId: 99, (10, 1)));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CancelOrder_RestoresStock()
    {
        var created = await (await _client.PostAsJsonAsync("/api/orders", Request(1, (10, 2))))
            .Content.ReadFromJsonAsync<OrderDto>();

        var response = await _client.PostAsync($"/api/orders/{created!.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using var db = factory.CreateDbContext();
        (await db.Products.SingleAsync(p => p.Id == 10)).Stock.Should().Be(5);
        (await db.Orders.SingleAsync()).Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task CancelOrder_AfterTwentyFourHours_ReturnsBadRequest()
    {
        // Servis saati DateTime.UtcNow'dan okuduğu için saati ileri saramıyoruz.
        // Geçici çözüm: servisi atlayıp siparişi doğrudan veritabanına "eski" tarihle yazmak.
        // (Anemik model buna izin verir; ama artık testin verisi iş kurallarından geçmedi.)
        await using (var db = factory.CreateDbContext())
        {
            db.Orders.Add(new Order
            {
                Id = 100,
                CustomerId = 1,
                CreatedAtUtc = DateTime.UtcNow.AddHours(-25),
                Status = OrderStatus.Pending,
            });
            await db.SaveChangesAsync();
        }

        var response = await _client.PostAsync("/api/orders/100/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
