using FluentAssertions;
using M05.TestableDesign.CheckoutFeature;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using M05.TestableDesign.Tests.Builders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 12 — "NSubstitute daha kısa bir alternatif sunar"
///
/// Aynı senaryoyu önce Moq, sonra NSubstitute ile yazıyoruz; böylece
/// sözdizimi farkı yan yana görülür:
///
///   İş               | Moq                                         | NSubstitute
///   -----------------|---------------------------------------------|--------------------------------------
///   Oluştur          | new Mock&lt;T&gt;()  →  mock.Object              | Substitute.For&lt;T&gt;()  (nesnenin kendisi)
///   Yanıt ver        | Setup(x =&gt; x.M(...)).ReturnsAsync(v)      | sub.M(...).Returns(v)
///   Herhangi argüman | It.IsAny&lt;T&gt;()                           | Arg.Any&lt;T&gt;()
///   Koşullu argüman  | It.Is&lt;T&gt;(x =&gt; ...)                     | Arg.Is&lt;T&gt;(x =&gt; ...)
///   Hata fırlat      | ThrowsAsync(ex)                             | ThrowsAsync(ex)  (ExceptionExtensions)
///   Doğrula          | Verify(x =&gt; x.M(...), Times.Once)          | await sub.Received(1).M(...)
///   Çağrılmadı       | Verify(..., Times.Never)                    | await sub.DidNotReceive().M(...)
///
///   (FakeItEasy: A.Fake&lt;T&gt;(), A.CallTo(() =&gt; ...).Returns(...), MustHaveHappenedOnceExactly())
///
/// Fark KOZMETİKTİR. Asıl beceri, NEYİ taklit edeceğinizi ve NEYİ
/// doğrulayacağınızı bilmektir — bunu hangi kütüphaneyle yaptığınız değil.
///
/// NSubstitute TUZAĞI: argüman eşleştirici (Arg.Any) ile düz değeri karıştırmayın.
/// Opsiyonel CancellationToken'a da Arg.Any verin; aksi halde
/// AmbiguousArgumentsException alabilirsiniz.
///
/// En alttaki test ise hiçbir kütüphane olmadan EL YAPIMI bir stub'ın da
/// pekâlâ yeterli olduğunu hatırlatır (bkz. Modül 04).
/// </summary>
public class NSubstituteComparisonTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    // ----------------------------------------------------------------------
    // 1) MOQ — referans yazım
    // ----------------------------------------------------------------------

    [Fact]
    public async Task Moq_PayAsync_WithValidCoupon_CapturesDiscountedAmountOnce()
    {
        // Arrange
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        coupons
            .Setup(x => x.FindAsync("BAHAR10", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Coupons.TenPercentValid());
        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-MOQ"));

        var sut = new CheckoutService(
            gateway.Object, coupons.Object, new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        // Act
        var result = await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        // Assert
        result.Charged.Should().Be(Money.Try(900m));
        gateway.Verify(
            x => x.CaptureAsync("AUTH-MOQ", It.Is<Money>(m => m.Amount == 900m), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ----------------------------------------------------------------------
    // 2) NSUBSTITUTE — aynı senaryo, daha az tören
    // ----------------------------------------------------------------------

    [Fact]
    public async Task NSubstitute_PayAsync_WithValidCoupon_CapturesDiscountedAmountOnce()
    {
        // Arrange — .Object yok: substitute nesnenin KENDİSİDİR.
        var gateway = Substitute.For<IPaymentGateway>();
        var coupons = Substitute.For<ICouponRepository>();

        coupons.FindAsync("BAHAR10", Arg.Any<CancellationToken>())
            .Returns(Coupons.TenPercentValid());
        gateway.AuthorizeAsync(Arg.Any<Money>(), Arg.Any<CancellationToken>())
            .Returns(Authorization.Approve("AUTH-NSUB"));

        var sut = new CheckoutService(
            gateway, coupons, new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        // Act
        var result = await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        // Assert — Received(1): "tam olarak bir kez çağrıldı".
        result.Charged.Should().Be(Money.Try(900m));
        await gateway.Received(1).CaptureAsync(
            "AUTH-NSUB",
            Arg.Is<Money>(m => m.Amount == 900m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NSubstitute_PayAsync_WhenDeclined_DoesNotCapture()
    {
        // Arrange
        var gateway = Substitute.For<IPaymentGateway>();
        gateway.AuthorizeAsync(Arg.Any<Money>(), Arg.Any<CancellationToken>())
            .Returns(Authorization.Decline("Yetersiz bakiye"));

        var sut = new CheckoutService(
            gateway, Substitute.For<ICouponRepository>(), new FakeTimeProvider(Now),
            NullLogger<CheckoutService>.Instance);

        // Act
        var result = await sut.PayAsync(Money.Try(1_000m), couponCode: null);

        // Assert — DidNotReceive: para çekilmemiş olmalı.
        result.Failure.Should().Be("Yetersiz bakiye");
        await gateway.DidNotReceive().CaptureAsync(
            Arg.Any<string>(), Arg.Any<Money>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NSubstitute_PayAsync_WhenGatewayIsDown_PropagatesException()
    {
        // Arrange — ThrowsAsync, NSubstitute.ExceptionExtensions'tan gelir.
        var gateway = Substitute.For<IPaymentGateway>();
        gateway.AuthorizeAsync(Arg.Any<Money>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Ağ geçidi yanıt vermiyor"));

        var sut = new CheckoutService(
            gateway, Substitute.For<ICouponRepository>(), new FakeTimeProvider(Now),
            NullLogger<CheckoutService>.Instance);

        // Act
        var act = () => sut.PayAsync(Money.Try(1_000m), couponCode: null);

        // Assert
        await act.Should().ThrowAsync<HttpRequestException>()
            .WithMessage("*yanıt vermiyor*");
    }

    [Fact]
    public async Task NSubstitute_UnconfiguredCall_ReturnsAutoValue_NotNull()
    {
        // NSubstitute, ayarlanmamış Task<T?> çağrılarına otomatik değer döner
        // (referans tipte null, Task'ın kendisi null DEĞİL). Kupon "bulunamadı" sayılır.
        var coupons = Substitute.For<ICouponRepository>();

        var coupon = await coupons.FindAsync("YOK");

        coupon.Should().BeNull();
    }

    // ----------------------------------------------------------------------
    // 3) KÜTÜPHANESİZ — çoğu zaman bu da yeter
    // ----------------------------------------------------------------------

    private sealed class HandwrittenGateway : IPaymentGateway
    {
        public List<(string Reference, Money Amount)> Captures { get; } = [];

        public Task<Authorization> AuthorizeAsync(Money amount, CancellationToken cancellationToken = default) =>
            Task.FromResult(Authorization.Approve("AUTH-EL"));

        public Task CaptureAsync(string reference, Money amount, CancellationToken cancellationToken = default)
        {
            Captures.Add((reference, amount));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task HandwrittenDouble_IsOftenEnough()
    {
        var gateway = new HandwrittenGateway();

        await gateway.AuthorizeAsync(Money.Try(100m));
        await gateway.CaptureAsync("AUTH-EL", Money.Try(100m));

        gateway.Captures.Should().ContainSingle()
            .Which.Amount.Amount.Should().Be(100m);
    }
}
