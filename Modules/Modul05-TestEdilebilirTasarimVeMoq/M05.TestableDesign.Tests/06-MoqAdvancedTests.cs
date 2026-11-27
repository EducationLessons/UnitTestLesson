using FluentAssertions;
using M05.TestableDesign.CheckoutFeature;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 08–09 — "Hataları ve durumlu işbirlikçileri modelle" +
///              "Asenkron metotları eşzamanlılığı gizlemeden taklit et"
///
///   Throws / ThrowsAsync → hata yolları
///   Callback             → geçen argümanı yakala veya değiştir
///   SetupSequence        → sıralı yanıtlar (İDARELİ kullanın!)
///   ReturnsAsync         → Task döndüren metotlar
///   TaskCompletionSource → zamanlama senaryonun parçasıysa
///
/// UYARI: Yalnızca GERÇEK SINIRIN yapabileceği davranışları modelleyin.
/// Gerçek ödeme sistemi "ilk çağrıda başarısız, ikincide başarılı" olabilir mi?
/// Evet (geçici hata). O halde SetupSequence meşrudur.
/// </summary>
public class MoqAdvancedTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static CheckoutService CreateSut(IPaymentGateway gateway, ICouponRepository? coupons = null) =>
        new(gateway,
            coupons ?? Mock.Of<ICouponRepository>(),
            new FakeTimeProvider(Now),
            NullLogger<CheckoutService>.Instance);

    [Fact]
    public async Task PayAsync_WhenGatewayThrows_ExceptionPropagates()
    {
        var gateway = new Mock<IPaymentGateway>();

        // ThrowsAsync: sınırın gerçekten fırlatabileceği bir hatayı modelliyoruz.
        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Ödeme sağlayıcısına ulaşılamadı."));

        var sut = CreateSut(gateway.Object);

        var act = () => sut.PayAsync(Money.Try(100m), null);

        // CheckoutService bu hatayı YUTMUYOR; yukarı taşıyor. Bu bilinçli bir tasarım kararı
        // ve test onu belgeliyor.
        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task PayAsync_CallbackCapturesTheAuthorizedAmount()
    {
        var gateway = new Mock<IPaymentGateway>();
        Money? captured = null;

        // Callback: argümanı yakalayıp SONRADAN daha zengin assert yazabiliriz.
        // Karmaşık It.Is(...) ifadeleri yerine çoğu zaman daha okunaklıdır.
        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .Callback<Money, CancellationToken>((money, _) => captured = money)
            .ReturnsAsync(Authorization.Approve("AUTH-CB"));

        var sut = CreateSut(gateway.Object);

        await sut.PayAsync(Money.Try(1_234.56m), null);

        captured.Should().NotBeNull();
        captured!.Value.Amount.Should().Be(1_234.56m);
        captured.Value.Currency.Should().Be("TRY");
    }

    [Fact]
    public async Task PayAsync_SetupSequence_ModelsTransientFailureThenSuccess()
    {
        var gateway = new Mock<IPaymentGateway>();

        // SetupSequence: çağrı SIRASINA göre farklı yanıt.
        gateway
            .SetupSequence(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Decline("Geçici hata"))
            .ReturnsAsync(Authorization.Approve("AUTH-RETRY"));

        var sut = CreateSut(gateway.Object);

        var first = await sut.PayAsync(Money.Try(100m), null);
        var second = await sut.PayAsync(Money.Try(100m), null);

        first.IsSuccessful.Should().BeFalse();
        second.IsSuccessful.Should().BeTrue();

        // NOT: SetupSequence testi çağrı sırasına bağlar. Bu, uygulama detayına
        // yaklaşmaktır — yalnızca sıra gerçekten senaryonun parçasıysa kullanın.
    }

    [Fact]
    public async Task PayAsync_PropagatesCancellationTokenToTheBoundary()
    {
        var gateway = new Mock<IPaymentGateway>();
        using var cts = new CancellationTokenSource();

        gateway
            // Token'ın AYNISININ geçtiğini doğruluyoruz: iptal davranışı bir sözleşmedir.
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), cts.Token))
            .ReturnsAsync(Authorization.Approve("AUTH-CT"));

        var sut = CreateSut(gateway.Object);

        var result = await sut.PayAsync(Money.Try(100m), null, cts.Token);

        result.IsSuccessful.Should().BeTrue();
        gateway.Verify(x => x.CaptureAsync("AUTH-CT", It.IsAny<Money>(), cts.Token), Times.Once);
    }

    [Fact]
    public async Task PayAsync_WithTaskCompletionSource_LetsTheTestControlTiming()
    {
        // TaskCompletionSource: "yanıt ne zaman gelsin?" kararını TEST verir.
        // Yalnızca ZAMANLAMA senaryonun parçasıysa kullanın (yarış durumu, timeout...).
        var tcs = new TaskCompletionSource<Authorization>();
        var gateway = new Mock<IPaymentGateway>();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .Returns(tcs.Task);

        var sut = CreateSut(gateway.Object);

        var pending = sut.PayAsync(Money.Try(100m), null);

        pending.IsCompleted.Should().BeFalse("ağ geçidi henüz yanıt vermedi");

        // Şimdi yanıtı biz veriyoruz.
        tcs.SetResult(Authorization.Approve("AUTH-TCS"));

        var result = await pending;
        result.Reference.Should().Be("AUTH-TCS");
    }

    [Fact]
    public void MockOf_CreatesQuickStubsForUninterestingDependencies()
    {
        // Mock.Of<T>(): tek satırlık "umursamıyorum" double'ı.
        // Modül 04'teki DUMMY'nin Moq karşılığıdır.
        ICouponRepository dummy = Mock.Of<ICouponRepository>();

        dummy.Should().NotBeNull();
    }
}
