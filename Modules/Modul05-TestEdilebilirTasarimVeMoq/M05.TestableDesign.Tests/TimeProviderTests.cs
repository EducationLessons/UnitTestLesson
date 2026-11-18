using FluentAssertions;
using M05.TestableDesign.Legacy;
using Microsoft.Extensions.Time.Testing;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 03 — "TimeProvider zamanı deterministik yapar"
///
///   Üretimde : TimeProvider.System
///   Testte   : FakeTimeProvider
///
/// Böylece gece yarısı, kupon bitişi, timer sınırı gibi senaryoları
/// Thread.Sleep BEKLEMEDEN, anında test edebiliriz.
/// </summary>
public class TimeProviderTests
{
    [Theory]
    [InlineData(21, false)]  // gece tarifesi henüz başlamadı
    [InlineData(22, true)]   // sınır: 22:00 DAHİL
    [InlineData(3, true)]    // gece
    [InlineData(5, true)]    // sınır: 06:00'dan önce
    [InlineData(6, false)]   // sınır: 06:00 HARİÇ
    [InlineData(14, false)]  // gündüz
    public void CalculateNightDiscountPrice_DependsOnInjectedClock(int hour, bool expectDiscount)
    {
        // Arrange — saati biz belirliyoruz.
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, hour, 0, 0, TimeSpan.Zero));
        var sut = new TestablePriceService(clock);

        // Act
        var price = sut.CalculateNightDiscountPrice(100m);

        // Assert
        price.Should().Be(expectDiscount ? 80m : 100m);
    }

    [Fact]
    public void Advance_MovesTimeForwardInstantly()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 21, 59, 0, TimeSpan.Zero));
        var sut = new TestablePriceService(clock);

        sut.CalculateNightDiscountPrice(100m).Should().Be(100m);

        // Zamanı 1 dakika ileri sarıyoruz — GERÇEKTE hiç beklemeden.
        clock.Advance(TimeSpan.FromMinutes(1));

        sut.CalculateNightDiscountPrice(100m).Should().Be(80m);
    }

    [Fact]
    public void LegacyService_CannotBeTestedDeterministically()
    {
        // Bu test, kötü tasarımın bedelini GÖSTERİYOR.
        // HardToTestPriceService içeriden DateTime.UtcNow ve Random kullandığı için
        // sonucun ne olacağını ÖNCEDEN bilemeyiz. Yazabileceğimiz tek şey,
        // "en azından patlamıyor" gibi değersiz bir assert.
        var legacy = new HardToTestPriceService();

        var price = legacy.CalculateNightDiscountPrice(100m);

        // İki olasılıktan birini kabul etmek zorundayız → test neredeyse hiçbir şey korumuyor.
        price.Should().BeInRange(75m, 100m);

        // DERS: Testi yazamıyorsanız sorun testte değil, TASARIMDADIR.
    }

    [Fact]
    public void InjectedJitter_MakesEvenRandomnessDeterministic()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 23, 0, 0, TimeSpan.Zero));

        // Rastgeleliği de dışarıdan veriyoruz → tam kontrol.
        var sut = new TestablePriceService(clock, jitterFactory: () => 3);

        sut.CalculateNightDiscountPrice(100m).Should().Be(77m); // 100 * 0.8 - 3
    }
}
