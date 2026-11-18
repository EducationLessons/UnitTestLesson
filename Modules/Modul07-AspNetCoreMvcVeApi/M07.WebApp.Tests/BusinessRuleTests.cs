using FluentAssertions;
using M07.WebApp.Domain;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 09 — "İş kurallarını web katmanının ALTINDA test edin"
///
/// Bu testler hiçbir ASP.NET tipine dokunmuyor: ne Controller, ne HttpContext,
/// ne ModelState. Bu yüzden en hızlı, en sağlam ve en yüksek değerli testlerdir.
///
/// Kural: web katmanı testlerinizde kombinasyon patlaması yaşıyorsanız,
/// muhtemelen iş kuralı yanlış katmandadır.
/// </summary>
public class BusinessRuleTests
{
    [Theory]
    [InlineData(0, 100, true)]        // yeni ürün: mevcut fiyat yok
    [InlineData(100, 150, true)]      // sınır: tam %50 zam
    [InlineData(100, 150.01, false)]  // sınır: %50'nin bir kuruş üstü
    [InlineData(100, 90, true)]       // indirim her zaman serbest
    [InlineData(100, 0, false)]       // pozitif olmalı
    [InlineData(100, -5, false)]
    public void CanChangePrice_EnforcesIncreaseLimit(
        decimal currentPrice, decimal newPrice, bool expected)
    {
        PricingRules.CanChangePrice(currentPrice, newPrice, out _).Should().Be(expected);
    }

    [Fact]
    public void CanChangePrice_AboveMaxPrice_IsRejectedWithReason()
    {
        var allowed = PricingRules.CanChangePrice(
            currentPrice: 0m, PricingRules.MaxPrice + 1m, out var reason);

        allowed.Should().BeFalse();
        reason.Should().Contain("üzerinde olamaz");
    }

    [Fact]
    public void CanChangePrice_WhenAllowed_ReasonIsNull()
    {
        PricingRules.CanChangePrice(100m, 120m, out var reason).Should().BeTrue();

        reason.Should().BeNull();
    }
}
