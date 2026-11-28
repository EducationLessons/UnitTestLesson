using FluentAssertions;
using M11.Layered.Core.Entities;
using M11.Layered.Core.Exceptions;
using M11.Layered.Core.Repositories;
using M11.Layered.Core.Services;
using M11.Layered.Service;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace M11.Layered.Unit.Tests;

/// <summary>
/// İPTAL KURALI (K5) ve SİSTEM SAATİ PROBLEMİ.
///
/// OrderService "şimdi"yi DateTime.UtcNow ile kendisi okuyor. Testte saati kontrol edemiyoruz.
/// Yapabildiğimiz tek şey, siparişin CreatedAtUtc değerini GERÇEK saate göre geriye atmak.
///   • "25 saat önce" ve "1 saat önce" çalışır ama "tam 24 saat" sınırını test edemeyiz:
///     test ile servis arasında geçen milisaniyeler sonucu değiştirebilir.
///   • Bu yüzden aynı dosyayı yarın, CI'da veya yavaş bir makinede çalıştırmak risklidir.
/// Clean Architecture modülünde aynı kural TimeProvider ile deterministik test edilir.
/// </summary>
public sealed class OrderServiceCancelOrderTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly OrderService _sut;

    public OrderServiceCancelOrderTests()
    {
        _sut = new OrderService(
            _products.Object,
            _customers.Object,
            _orders.Object,
            _unitOfWork.Object,
            _notifications.Object,
            NullLogger<OrderService>.Instance);
    }

    private Order GivenOrder(DateTime createdAtUtc, OrderStatus status = OrderStatus.Pending)
    {
        var order = new Order
        {
            Id = 7,
            CustomerId = 1,
            CreatedAtUtc = createdAtUtc,
            Status = status,
            Lines = [new OrderLine { ProductId = 10, Quantity = 2, UnitPrice = 100m }],
        };
        _orders.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(order);
        return order;
    }

    [Fact]
    public async Task Cancel_WithinTwentyFourHours_CancelsAndRestoresStock()
    {
        var order = GivenOrder(DateTime.UtcNow.AddHours(-1));
        var product = new Product { Id = 10, Stock = 3 };
        _products.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(product);

        await _sut.CancelOrderAsync(7);

        order.Status.Should().Be(OrderStatus.Cancelled);
        product.Stock.Should().Be(5);
        _unitOfWork.Verify(u => u.CommitAsync(), Times.Once);
    }

    [Fact]
    public async Task Cancel_AfterTwentyFourHours_Throws()
    {
        // Gerçek saate bağımlı: "25 saat önce" seçmek zorundayız, sınırın kendisini değil.
        GivenOrder(DateTime.UtcNow.AddHours(-25));

        var act = () => _sut.CancelOrderAsync(7);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*24 saati*");
    }

    [Fact]
    public async Task Cancel_WhenAlreadyCancelled_Throws()
    {
        GivenOrder(DateTime.UtcNow, OrderStatus.Cancelled);

        var act = () => _sut.CancelOrderAsync(7);

        await act.Should().ThrowAsync<BusinessException>();
    }
}
