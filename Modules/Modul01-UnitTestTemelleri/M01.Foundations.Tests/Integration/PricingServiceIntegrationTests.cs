using M01.Foundations.Domain;
using M01.Foundations.Infrastructure;
using M01.Foundations.Ports;

namespace M01.Foundations.Tests.Integration;

/// <summary>
/// KONU 02 — "Unit, Integration ve End-to-End"
///
/// Fark, KULLANILAN FRAMEWORK değil, GEÇİLEN SINIRDIR.
/// Bu testler de xUnit ile yazılıyor; ama artık İKİ GERÇEK BİLEŞENİ
/// (PricingService + InMemoryExchangeRateProvider) birlikte çalıştırıyoruz.
///
/// Not: burada hâlâ süreç içindeyiz. Gerçek HTTP/DB'ye çıkıldığında
/// maliyet ve kırılganlık artar — bu yüzden test piramidinin ortasında
/// daha AZ sayıda böyle test bulunur (bkz. Modül 09).
///
/// [Trait] ile etiketlediğimiz için CI'da şu şekilde ayrıştırabiliriz:
///   dotnet test --filter "Kapsam=Unit"
///   dotnet test --filter "Kapsam=Integration"
/// </summary>
[Trait("Kapsam", "Integration")]
public class PricingServiceIntegrationTests
{
    private static Cart CartWorth2000()
    {
        var cart = new Cart();
        cart.Add(new CartLine("MONITOR-27", 2_000m, 1));
        return cart;
    }

    [Fact]
    public async Task TotalInAsync_UsesRateFromProvider()
    {
        // Arrange: iki gerçek bileşeni birbirine bağlıyoruz.
        IExchangeRateProvider provider =
            new InMemoryExchangeRateProvider(new Dictionary<string, decimal> { ["USD"] = 40m });
        var sut = new PricingService(provider);

        // Act
        var total = await sut.TotalInAsync(CartWorth2000(), "USD");

        // Assert: 2000 TL - %200 indirim = 1800 TL → 1800 / 40 = 45 USD
        Assert.Equal(45m, total);
    }

    [Fact]
    public async Task TotalInAsync_WhenCurrencyIsUnknown_PropagatesProviderFailure()
    {
        IExchangeRateProvider provider =
            new InMemoryExchangeRateProvider(new Dictionary<string, decimal> { ["USD"] = 40m });
        var sut = new PricingService(provider);

        // Sınırın hata davranışının yukarı doğru nasıl aktığını doğruluyoruz.
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => sut.TotalInAsync(CartWorth2000(), "JPY"));
    }

    [Fact]
    public async Task TotalInAsync_WhenRateIsInvalid_ThrowsInvalidOperation()
    {
        IExchangeRateProvider provider =
            new InMemoryExchangeRateProvider(new Dictionary<string, decimal> { ["USD"] = 0m });
        var sut = new PricingService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.TotalInAsync(CartWorth2000(), "USD"));
    }
}
