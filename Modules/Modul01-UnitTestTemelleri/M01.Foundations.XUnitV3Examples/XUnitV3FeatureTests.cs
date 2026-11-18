using M01.Foundations.Domain;

namespace M01.Foundations.XUnitV3Examples;

/// <summary>
/// KONU 05 — "xUnit v2 ve v3"
///
/// Testlerin YAZIMI v2 ile neredeyse aynıdır ([Fact], [Theory], Assert.*).
/// Değişen şey mimari ve çalıştırma modelidir:
///   • v3 test projesi bir Exe'dir → `dotnet run --project ...` ile doğrudan çalışır.
///   • Microsoft.Testing.Platform (MTP) yerleşiktir; VSTest adaptörü ile de çalışabilir.
///   • IAsyncLifetime artık Task değil ValueTask döner ve IAsyncDisposable'dan türer.
///   • TestContext.Current ile çalışan test, iptal belirteci ve çıktıya her yerden erişilir.
///   • Assert.Skip / Assert.SkipWhen ile test ÇALIŞMA ANINDA atlanabilir.
///
/// Geçiş için kontrol listesi: paketler (xunit → xunit.v3), OutputType=Exe,
/// hedef framework (net8.0+ / net472+) ve yaşam döngüsü imzaları.
/// </summary>
[Trait("Kapsam", "Unit")]
public class XUnitV3FeatureTests : IAsyncLifetime
{
    private decimal _threshold;

    // v2: Task InitializeAsync()      v3: ValueTask InitializeAsync()
    public ValueTask InitializeAsync()
    {
        _threshold = DiscountPolicy.Threshold;
        return ValueTask.CompletedTask;
    }

    // v2: Task DisposeAsync()         v3: ValueTask DisposeAsync() (IAsyncDisposable)
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public void CalculateDiscount_WhenSubtotalIsExactlyThreshold_AppliesDiscount()
    {
        // Yazım v2 ile birebir aynı: framework değişse de AAA değişmez.
        var discount = DiscountPolicy.CalculateDiscount(_threshold);

        Assert.Equal(100m, discount);
    }

    [Fact]
    public void TestContext_ExposesCurrentTestInformation()
    {
        // v3'te ITestOutputHelper'ı constructor'a enjekte etmek zorunda değilsiniz.
        var context = TestContext.Current;

        context.TestOutputHelper?.WriteLine("Bu satır test çıktısına yazılır.");

        Assert.Equal(nameof(TestContext_ExposesCurrentTestInformation), context.TestMethod?.MethodName);
    }

    [Fact]
    public async Task CancellationToken_ComesFromTestContext()
    {
        // v3: test zaman aşımına uğrar veya iptal edilirse bu token tetiklenir.
        // Asenkron çağrılara iletmek, takılan testlerin temiz kapanmasını sağlar.
        var token = TestContext.Current.CancellationToken;

        await Task.Delay(1, token);

        Assert.False(token.IsCancellationRequested);
    }

    [Fact]
    public void AssertSkipWhen_SkipsAtRuntime()
    {
        // v2'de Skip yalnızca öznitelikte SABİT bir metin olabilirdi: [Fact(Skip = "...")].
        // v3'te koşula bağlı olarak ÇALIŞMA ANINDA atlanabilir.
        // Burada koşul hep yanlış → test normal çalışır ve geçer.
        Assert.SkipWhen(Environment.GetEnvironmentVariable("M01_SKIP_DEMO") == "1",
            "M01_SKIP_DEMO=1 ayarlandığı için atlandı.");

        Assert.Equal(0m, DiscountPolicy.CalculateDiscount(999.99m));
    }

    [Theory]
    [InlineData(2_500, 250)]
    [InlineData(999.99, 0)]
    public void CalculateDiscount_ReturnsExpectedAmount(double subtotal, double expected)
    {
        Assert.Equal((decimal)expected, DiscountPolicy.CalculateDiscount((decimal)subtotal));
    }
}
