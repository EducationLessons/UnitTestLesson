using FluentAssertions;
using M11.Layered.Core.Dtos;
using M11.Layered.Core.Entities;
using M11.Layered.Core.Exceptions;
using M11.Layered.Core.Repositories;
using M11.Layered.Core.Services;
using M11.Layered.Service;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace M11.Layered.Unit.Tests;

/// <summary>
/// ŞİŞMAN SERVİSİ UNIT TEST ETMEK — ZORLUĞU HİSSEDİN.
///
/// Test etmek istediğimiz kurallar aslında saf hesaplar ("VIP %10 indirim", "500 TL üstü kargo bedava").
/// Ama bu kurallar OrderService'in içinde, veri erişimi ve bildirimle iç içe.
/// Sonuç: HER test için 6 bağımlılığı kurmak zorundayız.
///
/// Dikkat edin:
///   • Kurulum (constructor + Given... yardımcıları) testlerin kendisinden uzun.
///   • Bir kuralı test ederken ilgisiz mock'ları (bildirim, unit of work) yine de hazırlıyoruz.
///   • Servise yeni bir bağımlılık eklenirse BU DOSYADAKİ HER TEST derlenmez hâle gelir.
///   • Bazı testler sonucu değil "Update çağrıldı mı?" gibi iç adımları doğruluyor (kırılgan).
/// </summary>
public sealed class OrderServicePlaceOrderTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly OrderService _sut;

    public OrderServicePlaceOrderTests()
    {
        _sut = new OrderService(
            _products.Object,
            _customers.Object,
            _orders.Object,
            _unitOfWork.Object,
            _notifications.Object,
            NullLogger<OrderService>.Instance);
    }

    private Customer GivenCustomer(bool isVip = false)
    {
        var customer = new Customer { Id = 1, Name = "Ayşe", Email = "ayse@ornek.com", IsVip = isVip };
        _customers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(customer);
        return customer;
    }

    private Product GivenProduct(int id, decimal price, int stock)
    {
        var product = new Product { Id = id, Name = $"Ürün-{id}", Price = price, Stock = stock };
        _products.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(product);
        return product;
    }

    private static PlaceOrderRequest Request(params (int ProductId, int Quantity)[] lines) =>
        new(1, lines.Select(l => new OrderLineRequest(l.ProductId, l.Quantity)).ToList());

    [Fact]
    public async Task PlaceOrder_ForVipCustomer_AppliesTenPercentDiscount()
    {
        // Arrange — tek bir yüzde hesabı için: müşteri + ürün mock'u (+ diğer 3 mock constructor'da)
        GivenCustomer(isVip: true);
        GivenProduct(id: 10, price: 400m, stock: 5);

        // Act
        var order = await _sut.PlaceOrderAsync(Request((10, 2)));

        // Assert
        order.Subtotal.Should().Be(800m);
        order.Discount.Should().Be(80m);
        order.ShippingFee.Should().Be(0m);
        order.Total.Should().Be(720m);
    }

    [Fact]
    public async Task PlaceOrder_BelowFiveHundred_AddsShippingFee()
    {
        GivenCustomer();
        GivenProduct(id: 10, price: 150m, stock: 5);

        var order = await _sut.PlaceOrderAsync(Request((10, 2)));

        order.ShippingFee.Should().Be(50m);
        order.Total.Should().Be(350m);
    }

    [Fact]
    public async Task PlaceOrder_DecreasesStock_AndUpdatesProduct()
    {
        GivenCustomer();
        var product = GivenProduct(id: 10, price: 100m, stock: 5);

        await _sut.PlaceOrderAsync(Request((10, 3)));

        // Anemik model: stok düşümünü servis yaptı; ürünü "elle" kontrol ediyoruz.
        product.Stock.Should().Be(2);
        // ...ve servisin Update çağırmayı unutmadığını doğruluyoruz (uygulama ayrıntısı!).
        _products.Verify(r => r.Update(product), Times.Once);
    }

    [Fact]
    public async Task PlaceOrder_WhenStockIsInsufficient_ThrowsAndSavesNothing()
    {
        GivenCustomer();
        GivenProduct(id: 10, price: 100m, stock: 1);

        var act = () => _sut.PlaceOrderAsync(Request((10, 2)));

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*yeterli stok yok*");
        _unitOfWork.Verify(u => u.CommitAsync(), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task PlaceOrder_WithInvalidQuantity_Throws(int quantity)
    {
        // Doğrulama müşteriyi okumadan önce yapıldığı için burada mock kurmadık.
        // Servisin içindeki satır sırası değişirse bu test de kırılır.
        var act = () => _sut.PlaceOrderAsync(Request((10, quantity)));

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task PlaceOrder_WhenCustomerDoesNotExist_ThrowsNotFound()
    {
        var act = () => _sut.PlaceOrderAsync(Request((10, 1)));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task PlaceOrder_Succeeds_SavesOrderAndNotifiesCustomer()
    {
        GivenCustomer();
        GivenProduct(id: 10, price: 100m, stock: 5);

        await _sut.PlaceOrderAsync(Request((10, 1)));

        _orders.Verify(r => r.AddAsync(It.Is<Order>(o => o.Status == OrderStatus.Pending)), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(), Times.Once);
        _notifications.Verify(n => n.SendAsync("ayse@ornek.com", It.IsAny<string>()), Times.Once);
    }
}
