using FluentAssertions;
using M05.TestableDesign.CheckoutFeature;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using M05.TestableDesign.Tests.Builders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 07 — "Çağrıları ve sayılarını doğrula"
///
///   Verify(ifade, Times.Once)   → tam 1 kez
///   Times.Never / Exactly(n) / AtLeastOnce() / Between(...)
///
/// ALTIN KURAL: ÇOK sayıda uygulama detayı doğrulaması yerine,
/// AZ sayıda YÜKSEK DEĞERLİ doğrulama yapın.
/// "Para tam olarak bir kez çekildi mi?" → değerli.
/// "Repository 2 kez sorgulandı mı?"    → değersiz ve kırılgan.
/// </summary>
public class MoqVerifyTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task PayAsync_WhenApproved_CapturesExactlyOnceWithSameAmount()
    {
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-77"));

        var sut = new CheckoutService(
            gateway.Object, coupons.Object,
            new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        await sut.PayAsync(Money.Try(500m), couponCode: null);

        // TEK, yüksek değerli doğrulama: doğru referansla, doğru tutarla, TAM BİR KEZ.
        // Çift çekim (double capture) gerçek bir üretim hatasıdır — bu yüzden Times.Once önemli.
        gateway.Verify(
            x => x.CaptureAsync(
                "AUTH-77",
                It.Is<Money>(m => m.Amount == 500m),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PayAsync_WhenDeclined_NeverCaptures()
    {
        var gateway = new Mock<IPaymentGateway>();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Decline("Kart bloke"));

        var sut = new CheckoutService(
            gateway.Object, Mock.Of<ICouponRepository>(),
            new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        await sut.PayAsync(Money.Try(500m), couponCode: null);

        gateway.Verify(
            x => x.CaptureAsync(It.IsAny<string>(), It.IsAny<Money>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PayAsync_WithoutCouponCode_NeverQueriesCouponRepository()
    {
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-1"));

        var sut = new CheckoutService(
            gateway.Object, coupons.Object,
            new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        await sut.PayAsync(Money.Try(500m), couponCode: null);

        // Gereksiz veritabanı erişimi bir PERFORMANS sözleşmesidir; doğrulaması meşrudur.
        coupons.Verify(
            x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        // VerifyNoOtherCalls: "başka hiçbir şey çağrılmadı" der. Güçlü ama KIRILGAN;
        // yalnızca sınırın tamamı sözleşmeyse kullanın.
        coupons.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PayAsync_WithCoupon_QueriesRepositoryWithExactCode()
    {
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        coupons
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Coupons.HalfPrice());

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-50"));

        var sut = new CheckoutService(
            gateway.Object, coupons.Object,
            new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        var result = await sut.PayAsync(Money.Try(1_000m), "YARIYIL50");

        result.Charged.Amount.Should().Be(500m);
        coupons.Verify(x => x.FindAsync("YARIYIL50", It.IsAny<CancellationToken>()), Times.Once);
    }
}
