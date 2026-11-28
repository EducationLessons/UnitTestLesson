using FluentAssertions;
using Microsoft.Extensions.Time.Testing;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 03 — "TimeProvider zamanı deterministik yapar"
///
///   Üretimde : TimeProvider.System
///   Testte   : FakeTimeProvider
///
/// Saati biz belirlediğimiz için Thread.Sleep BEKLEMEDEN, anında test ederiz.
/// </summary>
public class TimeProviderTests
{
    [Theory]
    [InlineData(14, 100)] // gündüz → indirim yok
    [InlineData(23, 80)]  // gece   → %20 indirim
    public void CalculateNightDiscountPrice_UsesInjectedClock(int hour, decimal expectedPrice)
    {
        // Arrange — saati biz belirliyoruz.
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, hour, 0, 0, TimeSpan.Zero));
        var sut = new TestablePriceService(clock);

        // Act
        var price = sut.CalculateNightDiscountPrice(100m);

        // Assert
        price.Should().Be(expectedPrice);
    }

    [Fact]
    public void Advance_MovesTimeForwardInstantly()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 21, 59, 0, TimeSpan.Zero));
        var sut = new TestablePriceService(clock);

        sut.CalculateNightDiscountPrice(100m).Should().Be(100m); // 21:59 → gündüz tarifesi

        // Zamanı 1 dakika ileri sarıyoruz — GERÇEKTE hiç beklemeden.
        clock.Advance(TimeSpan.FromMinutes(1));

        sut.CalculateNightDiscountPrice(100m).Should().Be(80m); // 22:00 → gece tarifesi
    }
}
