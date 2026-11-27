using FluentAssertions;
using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 09 — "FluentAssertions okunabilirliği artırır"
///
/// Akıcı sözdizimi, özellikle NESNE GRAFİKLERİ ve KOLEKSİYONLARDA
/// hem testi hem de hata mesajını okunaklı hale getirir.
///
/// LİSANS NOTU (eğitimde mutlaka söyleyin):
/// FluentAssertions 8.x ticari lisansa geçti. 7.x sürümü Apache-2.0 ve ücretsizdir.
/// Bu repoda bilinçli olarak 7.x kullanıyoruz. Ücretsiz alternatifler: Shouldly, AwesomeAssertions.
///
/// UYARI: BeEquivalentTo gibi geniş karşılaştırmalar çok şey doğrular ama
/// testin NİYETİNİ gizleyebilir. Karşılaştırma kapsamını bilinçli seçin.
/// </summary>
public class FluentAssertionsTests
{
    [Fact]
    public void Price_AfterIncrease_HasExpectedValue()
    {
        var product = new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5);

        product.IncreasePriceByPercent(20m);

        // xUnit karşılığı: Assert.Equal(300m, product.Price)
        product.Price.Should().Be(300m);
        product.Price.Should().BeGreaterThan(250m).And.BeLessThanOrEqualTo(300m);
    }

    [Fact]
    public void InStock_ReturnsOnlyAvailableProductsOrderedByName()
    {
        var catalog = new Catalog();
        catalog.Add(new Product("C-1", "Cetvel", 8m, 0));
        catalog.Add(new Product("B-1", "Bant", 15m, 9));
        catalog.Add(new Product("A-1", "Ampul", 30m, 4));

        var inStock = catalog.InStock();

        inStock.Should().HaveCount(2)
            .And.OnlyContain(p => p.Stock > 0)
            .And.BeInAscendingOrder(p => p.Name);

        inStock.Select(p => p.ProductCode).Should().ContainInOrder("A-1", "B-1");
    }

    [Fact]
    public void Reserve_WithTooLargeQuantity_ThrowsWithMessage()
    {
        var product = new Product("KLAVYE-01", "Mekanik Klavye", 750m, stock: 2);

        var act = () => product.Reserve(5);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Yetersiz stok*");
    }

    [Fact]
    public void BeEquivalentTo_ComparesStructurally()
    {
        var notification = NotificationFactory.Create("ali@ornek.com", "email");

        // Yapısal karşılaştırma: alan alan eşit mi?
        notification.Should().BeEquivalentTo(
            new EmailNotification("ali@ornek.com", "Siparişiniz hazırlanıyor"));
    }
}
