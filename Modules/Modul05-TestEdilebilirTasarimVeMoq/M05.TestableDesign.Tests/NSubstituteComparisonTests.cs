using FluentAssertions;
using M05.TestableDesign.Domain;
using M05.TestableDesign.Ports;

namespace M05.TestableDesign.Tests;

/// <summary>
/// KONU 12 — "NSubstitute daha kısa bir alternatif sunar"
///
/// Bu repoda tek bir mock kütüphanesi (Moq) kullanıyoruz; ama sözdizimi
/// farkını bilmeniz gerekir, çünkü ekipler arasında değişir:
///
///   Moq:
///     var gw = new Mock&lt;IPaymentGateway&gt;();
///     gw.Setup(x =&gt; x.AuthorizeAsync(total, default)).ReturnsAsync(approved);
///     var sut = new CheckoutService(gw.Object, ...);
///     gw.Verify(x =&gt; x.CaptureAsync(...), Times.Once);
///
///   NSubstitute:
///     var gw = Substitute.For&lt;IPaymentGateway&gt;();
///     gw.AuthorizeAsync(total).Returns(approved);
///     var sut = new CheckoutService(gw, ...);
///     await gw.Received(1).CaptureAsync(...);
///
///   FakeItEasy:
///     var gw = A.Fake&lt;IPaymentGateway&gt;();
///     A.CallTo(() =&gt; gw.AuthorizeAsync(total, default)).Returns(approved);
///     A.CallTo(() =&gt; gw.CaptureAsync(...)).MustHaveHappenedOnceExactly();
///
/// Fark KOZMETİKTİR. Asıl beceri, NEYİ taklit edeceğinizi ve NEYİ
/// doğrulayacağınızı bilmektir — bunu hangi kütüphaneyle yaptığınız değil.
///
/// Aşağıdaki test, hiçbir kütüphane olmadan EL YAPIMI bir stub'ın da
/// pekâlâ yeterli olduğunu hatırlatır (bkz. Modül 04).
/// </summary>
public class NSubstituteComparisonTests
{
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
