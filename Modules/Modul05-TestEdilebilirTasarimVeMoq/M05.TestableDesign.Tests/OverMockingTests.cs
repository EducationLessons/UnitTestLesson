using FluentAssertions;
using M05.TestableDesign.CheckoutFeature;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 13 — "Aşırı mock'lama testleri kırılgan yapar"
///
/// Her iç çağrıyı doğrularsanız, refactoring bir TEST HATASINA dönüşür.
/// Oysa refactoring davranışı değiştirmez — test kırılmamalıydı.
///
/// Aşağıda AYNI davranışı iki farklı testle doğruluyoruz.
/// İkisi de bugün geçiyor; ama biri yarın sizi yavaşlatacak.
/// </summary>
public class OverMockingTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static (CheckoutService Sut, Mock<IPaymentGateway> Gateway, Mock<ICouponRepository> Coupons) Build()
    {
        var gateway = new Mock<IPaymentGateway>();
        var coupons = new Mock<ICouponRepository>();

        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-OK"));

        coupons
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Coupon("BAHAR10", 0.10m, Now.AddDays(30)));

        var sut = new CheckoutService(
            gateway.Object, coupons.Object, new FakeTimeProvider(Now), NullLogger<CheckoutService>.Instance);

        return (sut, gateway, coupons);
    }

    [Fact]
    public async Task GOOD_AssertsObservableOutcome()
    {
        // ✅ İYİ: Sonuca bakıyoruz. Bu test, iç akış tamamen yeniden yazılsa bile
        //         DAVRANIŞ aynı kaldığı sürece geçmeye devam eder.
        var (sut, gateway, _) = Build();

        var result = await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        result.IsSuccessful.Should().BeTrue();
        result.Charged.Amount.Should().Be(900m);

        // Tek, gerçekten önemli davranış doğrulaması: para bir kez çekildi.
        gateway.Verify(
            x => x.CaptureAsync(It.IsAny<string>(), It.Is<Money>(m => m.Amount == 900m), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task BAD_OverSpecifiesEveryInternalInteraction()
    {
        // ❌ KÖTÜ: Aşağıdaki doğrulamalar UYGULAMA DETAYINI dondurur.
        //          Örneğin kupon önbelleğe (cache) alınırsa FindAsync bir daha çağrılmaz
        //          ve bu test kırılır — oysa kullanıcı açısından hiçbir şey değişmedi.
        var (sut, gateway, coupons) = Build();

        await sut.PayAsync(Money.Try(1_000m), "BAHAR10");

        coupons.Verify(x => x.FindAsync("BAHAR10", It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(x => x.CaptureAsync(It.IsAny<string>(), It.IsAny<Money>(), It.IsAny<CancellationToken>()), Times.Once);
        gateway.VerifyNoOtherCalls();
        coupons.VerifyNoOtherCalls();

        // DERS: "Bu doğrulama kırılırsa, KULLANICI için bir şey bozulmuş olur mu?"
        //       Cevap hayırsa, o doğrulamayı silin.
    }
}
