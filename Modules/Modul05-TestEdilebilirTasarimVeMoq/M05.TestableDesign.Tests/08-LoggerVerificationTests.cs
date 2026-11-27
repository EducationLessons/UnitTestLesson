using FluentAssertions;
using M05.TestableDesign.CheckoutFeature;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;
using M05.TestableDesign.Tests.Doubles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 10 — "ILogger'ı log sözleşmesi üzerinden doğrula"
///
/// Aşağıda AYNI davranışı iki yolla doğruluyoruz:
///   1) Kaydedici logger (okunaklı, önerilen),
///   2) Moq ile ham ILogger.Log ifadesi (çalışır ama okunması zor).
/// </summary>
public class LoggerVerificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private static Mock<IPaymentGateway> ApprovingGateway()
    {
        var gateway = new Mock<IPaymentGateway>();
        gateway
            .Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Authorization.Approve("AUTH-LOG"));
        return gateway;
    }

    [Fact]
    public async Task PayAsync_WithUnknownCoupon_LogsWarningWithStructuredCouponCode()
    {
        // Arrange
        var logger = new RecordingLogger<CheckoutService>();
        var coupons = new Mock<ICouponRepository>();
        coupons
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Coupon?)null);

        var sut = new CheckoutService(
            ApprovingGateway().Object, coupons.Object, new FakeTimeProvider(Now), logger);

        // Act
        await sut.PayAsync(Money.Try(100m), "GECERSIZ");

        // Assert — SEVİYE, OLAY KİMLİĞİ ve YAPILANDIRILMIŞ ÖZELLİK.
        var entry = logger.Entries.Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Warning);
        entry.EventId.Should().Be(CheckoutService.CouponRejected);
        entry.State["CouponCode"].Should().Be("GECERSIZ");

        // Tüm formatlanmış cümleyi doğrulamıyoruz — metin değişince test kırılmasın.
    }

    [Fact]
    public async Task PayAsync_WithValidCoupon_LogsNothing()
    {
        var logger = new RecordingLogger<CheckoutService>();
        var coupons = new Mock<ICouponRepository>();
        coupons
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Coupon("BAHAR10", 0.10m, Now.AddDays(1)));

        var sut = new CheckoutService(
            ApprovingGateway().Object, coupons.Object, new FakeTimeProvider(Now), logger);

        await sut.PayAsync(Money.Try(100m), "BAHAR10");

        logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task PayAsync_WithUnknownCoupon_CanAlsoBeVerifiedWithMoq()
    {
        // Aynı doğrulamanın Moq hâli. ÇALIŞIR ama okunması zordur;
        // ILogger.Log generic olduğu için It.IsAnyType gibi kaçamaklar gerekir.
        // Ekipte bu ifade tekrarlanıyorsa bir uzantı metodu veya kaydedici logger yazın.
        var logger = new Mock<ILogger<CheckoutService>>();
        var coupons = new Mock<ICouponRepository>();
        coupons
            .Setup(x => x.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Coupon?)null);

        var sut = new CheckoutService(
            ApprovingGateway().Object, coupons.Object, new FakeTimeProvider(Now), logger.Object);

        await sut.PayAsync(Money.Try(100m), "GECERSIZ");

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                CheckoutService.CouponRejected,
                It.Is<It.IsAnyType>((state, _) => state != null && state.ToString()!.Contains("GECERSIZ")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
