using FluentAssertions;
using M08.LayeredDdd.Application.Ports;
using M08.LayeredDdd.Application.UseCases;
using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.Events;
using M08.LayeredDdd.Domain.ValueObjects;
using M08.LayeredDdd.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M08.LayeredDdd.Tests.Application;

/// <summary>
/// KONU 06 — "Subcutaneous (deri altı) testler arayüzün ALTINDAN girer"
///
/// Subcutaneous test:
///   • sunum katmanının (UI/HTTP) ALTINDAN başlar,
///   • ama GERÇEK uygulama katmanlarını baştan sona geçer,
///   • yalnızca en dış altyapıyı (DB, kuyruk) hafif uygulamalarla değiştirir.
///
/// Nerede durur?
///   İzole unit testten GENİŞ, tam E2E'den HIZLI ve ODAKLI.
///
/// Ne zaman kullanılır?
///   Uygulama API'si stabil olan YÜKSEK DEĞERLİ kullanım senaryolarında.
/// </summary>
public class SubcutaneousTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task PlaceThenCancel_FullUseCaseFlowThroughRealLayers()
    {
        // Arrange — SADECE en dış altyapı bellek içi; Domain ve Application GERÇEK.
        var orders = new InMemoryOrderRepository();
        var events = new InMemoryDomainEventPublisher();
        var customers = new Mock<ICustomerDirectory>();
        customers
            .Setup(x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var clock = new FakeTimeProvider(Now);
        var handler = new PlaceOrderHandler(orders, customers.Object, events, clock);

        var command = new PlaceOrderCommand(
            OrderId.New(),
            CustomerId.New(),
            [new PlaceOrderLine("KLAVYE-01", 2, 750m), new PlaceOrderLine("MOUSE-01", 1, 250m)]);

        // Act 1 — sipariş ver
        var placeResult = await handler.HandleAsync(command);

        // Act 2 — kaydedilen aggregate üzerinden iptal et
        var saved = await orders.GetAsync(command.OrderId);
        clock.Advance(TimeSpan.FromHours(2));
        saved!.Cancel("Müşteri vazgeçti", clock.GetUtcNow());
        await orders.SaveAsync(saved);
        await events.PublishAsync(saved.DequeueEvents());

        // Assert — uçtan uca gözlemlenebilir sonuç
        placeResult.IsSuccessful.Should().BeTrue();
        placeResult.Total.Should().Be(1_750m);

        var reloaded = await orders.GetAsync(command.OrderId);
        reloaded!.Status.Should().Be(OrderStatus.Cancelled);

        events.Published.Should().HaveCount(2);
        events.Published.OfType<OrderPlaced>().Should().ContainSingle()
            .Which.OccurredAt.Should().Be(Now);
        events.Published.OfType<OrderCancelled>().Should().ContainSingle()
            .Which.OccurredAt.Should().Be(Now.AddHours(2));
    }
}
