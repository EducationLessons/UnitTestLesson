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
/// KONU 04–05 — "Application testleri kullanım senaryolarını doğrular" ve
///              "CQRS/MediatR handler'larını kullanım senaryosu olarak test et"
///
/// Handler'ı DOĞRUDAN new'liyoruz — MediatR'a, DI konteynerine, HTTP'ye gerek yok.
/// Doğruladıklarımız:
///   • komut girdisi ve sonuç,
///   • politika (sadık müşteri limiti),
///   • port etkileşimleri (kaydedildi mi? olay yayınlandı mı?),
///   • hata yolları.
///
/// Doğrulamadıklarımız: DI kayıtları, pipeline behavior'ları ve serileştirme.
/// Onlar ENTEGRASYON testinin konusudur — bkz. CommandPipelineIntegrationTests.
/// </summary>
public class PlaceOrderHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private sealed record Harness(
        PlaceOrderHandler Sut,
        InMemoryOrderRepository Orders,
        InMemoryDomainEventPublisher Events,
        Mock<ICustomerDirectory> Customers);

    private static Harness CreateHarness(bool isLoyal = false)
    {
        var orders = new InMemoryOrderRepository();
        var events = new InMemoryDomainEventPublisher();
        var customers = new Mock<ICustomerDirectory>();

        customers
            .Setup(x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(isLoyal);

        var sut = new PlaceOrderHandler(orders, customers.Object, events, new FakeTimeProvider(Now));

        return new Harness(sut, orders, events, customers);
    }

    private static PlaceOrderCommand Command(params PlaceOrderLine[] lines) =>
        new(OrderId.New(), CustomerId.New(), lines);

    [Fact]
    public async Task HandleAsync_WithValidCommand_PersistsOrderAndPublishesEvent()
    {
        // Arrange
        var harness = CreateHarness();
        var command = Command(new PlaceOrderLine("KLAVYE-01", 2, 750m));

        // Act
        var result = await harness.Sut.HandleAsync(command);

        // Assert #1 — SONUÇ
        result.IsSuccessful.Should().BeTrue();
        result.OrderId.Should().Be(command.OrderId);
        result.Total.Should().Be(1_500m);

        // Assert #2 — DURUM (gerçekten kaydedildi mi?)
        var saved = await harness.Orders.GetAsync(command.OrderId);
        saved.Should().NotBeNull();
        saved!.Status.Should().Be(OrderStatus.Placed);

        // Assert #3 — ANLAMLI YAN ETKİ (olay yayınlandı mı?)
        harness.Events.Published.Should().ContainSingle()
            .Which.Should().BeOfType<OrderPlaced>()
            .Which.Total.Amount.Should().Be(1_500m);
    }

    [Fact]
    public async Task HandleAsync_WithNoLines_FailsWithoutTouchingPorts()
    {
        var harness = CreateHarness();

        var result = await harness.Sut.HandleAsync(Command());

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be("Sipariş en az bir satır içermelidir.");
        harness.Events.Published.Should().BeEmpty();

        // Erken çıkış: müşteri servisi bile sorgulanmamalı.
        harness.Customers.Verify(
            x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ForStandardCustomer_EnforcesLowerLimit()
    {
        // POLİTİKA testi: sadık olmayan müşteri 50.000 TL üstünde sipariş veremez.
        var harness = CreateHarness(isLoyal: false);

        var result = await harness.Sut.HandleAsync(
            Command(new PlaceOrderLine("SUNUCU-01", 1, 60_000m)));

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Contain("limitini aşıyor");
        harness.Events.Published.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_ForLoyalCustomer_AllowsHigherLimit()
    {
        var harness = CreateHarness(isLoyal: true);

        var result = await harness.Sut.HandleAsync(
            Command(new PlaceOrderLine("SUNUCU-01", 1, 60_000m)));

        result.IsSuccessful.Should().BeTrue();
        result.Total.Should().Be(60_000m);
    }

    [Fact]
    public async Task HandleAsync_WhenDomainRuleIsViolated_ReturnsFailureInsteadOfThrowing()
    {
        // Alan katmanı istisna fırlatır; kullanım senaryosu bunu SONUCA çevirir.
        // Bu, web katmanının 500 yerine 400 dönebilmesini sağlar.
        var harness = CreateHarness(isLoyal: true);

        var result = await harness.Sut.HandleAsync(
            Command(new PlaceOrderLine("SUNUCU-01", 1, 600_000m)));

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task HandleAsync_PropagatesCancellationTokenToPorts()
    {
        var orders = new Mock<IOrderRepository>();
        var customers = new Mock<ICustomerDirectory>();
        var events = new Mock<IDomainEventPublisher>();
        using var cts = new CancellationTokenSource();

        customers
            .Setup(x => x.IsLoyalAsync(It.IsAny<CustomerId>(), cts.Token))
            .ReturnsAsync(true);

        var sut = new PlaceOrderHandler(orders.Object, customers.Object, events.Object, new FakeTimeProvider(Now));

        await sut.HandleAsync(Command(new PlaceOrderLine("KLAVYE-01", 1, 750m)), cts.Token);

        orders.Verify(x => x.SaveAsync(It.IsAny<Order>(), cts.Token), Times.Once);
        events.Verify(x => x.PublishAsync(It.IsAny<IReadOnlyList<IDomainEvent>>(), cts.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_SavesBeforePublishing()
    {
        // SIRALAMA burada gerçekten önemlidir: kaydedilmemiş bir siparişin
        // olayı yayınlanırsa aşağı akış sistemleri var olmayan veriye tepki verir.
        var callOrder = new List<string>();
        var orders = new Mock<IOrderRepository>();
        var events = new Mock<IDomainEventPublisher>();
        var customers = new Mock<ICustomerDirectory>();

        customers
            .Setup(x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        orders
            .Setup(x => x.SaveAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("save"))
            .Returns(Task.CompletedTask);

        events
            .Setup(x => x.PublishAsync(It.IsAny<IReadOnlyList<IDomainEvent>>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("publish"))
            .Returns(Task.CompletedTask);

        var sut = new PlaceOrderHandler(orders.Object, customers.Object, events.Object, new FakeTimeProvider(Now));

        await sut.HandleAsync(Command(new PlaceOrderLine("KLAVYE-01", 1, 750m)));

        callOrder.Should().Equal("save", "publish");
    }
}
