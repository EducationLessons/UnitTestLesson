using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using M12.Clean.Application.Orders;
using M12.Clean.Domain.Orders;
using M12.Clean.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace M12.Clean.Integration.Tests;

/// <summary>
/// INTEGRATION TEST — HTTP → handler → domain → EF Core → SQLite.
/// İş kurallarının ayrıntıları Domain unit testlerinde; burada katmanların doğru BAĞLANDIĞINI
/// (kayıt, yükleme, hata → HTTP kodu, saat) doğruluyoruz. Bu yüzden senaryo sayısı az.
/// </summary>
public sealed class OrdersApiTests(CleanApiFactory factory) : IClassFixture<CleanApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderCommand Command(int customerId, params (int ProductId, int Quantity)[] lines) =>
        new(customerId, lines.Select(l => new OrderItem(l.ProductId, l.Quantity)).ToList());

    private async Task<OrderResponse> PlaceAsync(PlaceOrderCommand command) =>
        (await (await _client.PostAsJsonAsync("/api/orders", command)).Content.ReadFromJsonAsync<OrderResponse>())!;

    [Fact]
    public async Task PlaceOrder_ReturnsCreated_WithCalculatedTotals_AndPersistsStock()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Command(customerId: 2, (10, 2)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        order!.Total.Should().Be(720m);

        await using var db = factory.CreateDbContext();
        (await db.Products.SingleAsync(p => p.Id == 10)).Stock.Should().Be(3);
    }

    [Fact]
    public async Task PlaceOrder_WhenStockIsInsufficient_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Command(customerId: 1, (20, 2)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PlaceOrder_ForUnknownCustomer_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", Command(customerId: 99, (10, 1)));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CancelOrder_RestoresStock()
    {
        var created = await PlaceAsync(Command(1, (10, 2)));

        var response = await _client.PostAsync($"/api/orders/{created.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using var db = factory.CreateDbContext();
        (await db.Products.SingleAsync(p => p.Id == 10)).Stock.Should().Be(5);
        (await db.Orders.SingleAsync()).Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task CancelOrder_AfterTwentyFourHours_ReturnsBadRequest()
    {
        // Siparişi API üzerinden (iş kurallarından geçerek) veriyoruz,
        // sonra saati ileri sarıyoruz. Veritabanına elle eski tarih yazmaya gerek yok.
        var created = await PlaceAsync(Command(1, (10, 1)));
        factory.Clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));

        var response = await _client.PostAsync($"/api/orders/{created.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
