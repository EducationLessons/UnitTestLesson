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
/// KONU 06 — "Moq double'ı oluştur ve yapılandır"
///
/// Üç adım:
///   1) var mock = new Mock&lt;IArayuz&gt;();
///   2) mock.Setup(x =&gt; x.Metot(...)).Returns(...);
///   3) SUT'a mock.Object'i enjekte et.
///
/// Argüman eşleştiriciler:
///   It.IsAny&lt;T&gt;()        → "hangi değer olursa olsun"
///   It.Is&lt;T&gt;(predicate)  → "şu koşulu sağlayan değer"
///
/// Tercih: eşleştiriciyi ANLAMLI olduğu kadar dar tutun.
/// Her şeye It.IsAny yazarsanız test, yanlış argümanı fark etmez.
/// </summary>
public class MoqBasicsTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Testlerin ortak kurulumunu tek yerde topluyoruz.</summary>
    private static (CheckoutService Sut, Mock<IPaymentGateway> Gateway, Mock<ICouponRepository> Coupons)
        CreateSut(FakeTimeProvider? clock = null)
    {
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        var sut = new CheckoutService(
            gateway.Object,
            coupons.Object,
            clock ?? new FakeTimeProvider(Now),
            NullLogger<CheckoutService>.Instance);

        return (sut, gateway, coupons);
    }

    [Fact]
    public async Task PayAsync_WhenAuthorizationIsApproved_ReturnsSuccess()
    {
        // Arrange
        var (sut, gateway, _) = CreateSut();

        gateway
            // It.IsAny: bu testte tutarın DEĞERİ önemli değil.
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-123"));

        // Act
        var result = await sut.PayAsync(Money.Try(1_000m), couponCode: null);

        // Assert — önce ÇIKTIYI doğruluyoruz.
        result.IsSuccessful.Should().BeTrue();
        result.Reference.Should().Be("AUTH-123");
        result.Charged.Should().Be(Money.Try(1_000m));
    }

    [Fact]
    public async Task PayAsync_WhenGatewayDeclines_ReturnsFailureWithReason()
    {
        var (sut, gateway, _) = CreateSut();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Decline("Yetersiz bakiye"));

        var result = await sut.PayAsync(Money.Try(1_000m), couponCode: null);

        result.IsSuccessful.Should().BeFalse();
        result.Failure.Should().Be("Yetersiz bakiye");
    }

    [Fact]
    public async Task PayAsync_WithValidCoupon_AuthorizesDiscountedAmount()
    {
        var (sut, gateway, coupons) = CreateSut();

        coupons
            .Setup(x => x.FindAsync("BAHAR10", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Coupons.TenPercentValid());

        // It.Is: burada tutar ANLAMLI. 1000 TL'nin %10 indirimlisi 900 TL olmalı.
        // Bu daraltma sayesinde, indirim yanlış hesaplanırsa Setup eşleşmez
        // ve mock varsayılan (null/false) döner → test kırılır.
        gateway
            .Setup(x => x.AuthorizeAsync(
                It.Is<Money>(m => m.Amount == 900m && m.Currency == "TRY"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-900"));

        var result = await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        result.IsSuccessful.Should().BeTrue();
        result.Charged.Amount.Should().Be(900m);
    }

    [Fact]
    public async Task PayAsync_WithExpiredCoupon_ChargesFullAmount()
    {
        // FakeTimeProvider ile "şu an"ı kuponun süresi DOLMUŞ olacak şekilde ayarlıyoruz.
        var (sut, gateway, coupons) = CreateSut();

        coupons
            .Setup(x => x.FindAsync("BAHAR10", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Coupons.TenPercentExpired());

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-FULL"));

        var result = await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        // Süresi geçmiş kupon indirim UYGULAMAZ.
        result.Charged.Amount.Should().Be(1_000m);
    }

    [Fact]
    public async Task PayAsync_WithNonPositiveAmount_FailsWithoutTouchingGateway()
    {
        var (sut, gateway, _) = CreateSut();

        var result = await sut.PayAsync(Money.Try(0m), couponCode: null);

        result.IsSuccessful.Should().BeFalse();

        // "Hiç çağrılmadı" da bir sözleşmedir.
        gateway.Verify(
            x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void MockBehaviorStrict_FailsOnUnconfiguredCalls()
    {
        // MockBehavior.Loose (varsayılan): kurulmamış çağrılar varsayılan değer döner.
        var loose = new Mock<ICouponRepository>();
        loose.Object.FindAsync("YOK").Should().NotBeNull();

        // MockBehavior.Strict: kurulmamış her çağrı HATA fırlatır.
        // Faydası: unuttuğunuz kurulumları erken yakalar.
        // Zararı: testi uygulama detayına sıkı sıkıya bağlar. Dikkatli kullanın.
        var strict = new Mock<IPaymentGateway>(MockBehavior.Strict);
        Action act = () => _ = strict.Object.AuthorizeAsync(Money.Try(1m));

        act.Should().Throw<MockException>();
    }
}
