using FluentAssertions;
using M12.Clean.Domain.Common;
using M12.Clean.Domain.Products;

namespace M12.Clean.Unit.Tests;

/// <summary>
/// ZENGİN MODEL TESTİ — mock yok, kurulum yok. Nesneyi oluştur, davranışı çağır, sonucu doğrula.
/// Katmanlı mimaride "stok eksiye düşmez" kuralını test etmek için OrderService + 6 mock gerekiyordu.
/// </summary>
public sealed class ProductTests
{
    [Fact]
    public void DecreaseStock_WithEnoughStock_ReducesStock()
    {
        var product = new Product("Klavye", 400m, stock: 5);

        product.DecreaseStock(3);

        product.Stock.Should().Be(2);
    }

    [Fact]
    public void DecreaseStock_BeyondAvailable_Throws_AndKeepsStock()
    {
        var product = new Product("Klavye", 400m, stock: 1);

        var act = () => product.DecreaseStock(2);

        act.Should().Throw<DomainException>().WithMessage("*yeterli stok yok*");
        product.Stock.Should().Be(1);
    }

    [Fact]
    public void IncreaseStock_AddsQuantity()
    {
        var product = new Product("Klavye", 400m, stock: 1);

        product.IncreaseStock(4);

        product.Stock.Should().Be(5);
    }

    [Theory]
    [InlineData("", 100, 1)]
    [InlineData("Klavye", 0, 1)]
    [InlineData("Klavye", 100, -1)]
    public void Constructor_WithInvalidData_Throws(string name, decimal price, int stock)
    {
        var act = () => new Product(name, price, stock);

        act.Should().Throw<DomainException>();
    }
}
