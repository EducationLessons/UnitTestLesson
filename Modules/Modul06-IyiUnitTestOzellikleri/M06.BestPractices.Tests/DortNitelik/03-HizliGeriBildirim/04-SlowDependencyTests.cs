using System.Diagnostics;
using System.Globalization;
using FluentAssertions;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 3 — HIZLI GERİ BİLDİRİM, ikinci örnek: YAVAŞ BAĞIMLILIK
/// Test edilen kod: aynı klasördeki 03-PriceConverter.cs
///
/// İlk örnekte (02 numaralı dosya) yavaşlığın kaynağı SAATİ beklemekti.
/// Burada kaynak bir DIŞ SERVİS: her test ağ gecikmesini öder.
///
/// Test etmek istediğimiz şey kur servisi değil, YUVARLAMA kuralı.
/// O hâlde servisi beklemek zorunda değiliz: yerine sabit kur veren bir stub koyarız.
/// </summary>
public class SlowDependencyTests
{
    /// <summary>Sabit kur döndüren sahte servis: ağ yok, bekleme yok.</summary>
    private sealed class StubExchangeRateClient(decimal rate) : IExchangeRateClient
    {
        public Task<decimal> GetUsdTryRateAsync() => Task.FromResult(rate);
    }

    [Fact]
    public async Task BAD_CallsTheRealService_PaysNetworkLatencyOnEveryRun()
    {
        // ❌ YAVAŞ: tek satırlık bir çarpma işlemini test etmek için ağ gecikmesi ödüyoruz.
        //    Ayrıca kuru biz belirleyemiyoruz: gerçek serviste kur yarın değişir,
        //    beklenen değer (400) tutmaz. Yuvarlama sınırlarını denemek de mümkün değil.
        var converter = new PriceConverter(new RemoteExchangeRateClient());
        var stopwatch = Stopwatch.StartNew();

        var result = await converter.ToTryAsync(10m);

        result.Should().Be(400m);

        // Maliyetin kanıtı: test en az ağ gecikmesi kadar sürer (burada ~300 ms).
        // Bu sınıfı kullanan 200 test = 1 dakika bekleme.
        stopwatch.Elapsed.Should().BeGreaterThan(RemoteExchangeRateClient.NetworkLatency * 0.9);
    }

    [Fact]
    public async Task GOOD_UsesAStubRate_NoWaiting()
    {
        // ✅ HIZLI: kur sabit ve bizim elimizde, bekleme yok.
        var converter = new PriceConverter(new StubExchangeRateClient(rate: 40m));

        var result = await converter.ToTryAsync(10m);

        result.Should().Be(400m);
    }

    [Theory]
    [InlineData("10.00", "40.000", "400.00")]
    [InlineData("9.99", "40.123", "400.83")]  // 400.82877 → yukarı yuvarlanır
    [InlineData("9.99", "40.111", "400.71")]  // 400.70889 → yukarı yuvarlanır
    [InlineData("1.00", "40.004", "40.00")]   // 40.004    → aşağı yuvarlanır
    [InlineData("0.00", "40.000", "0.00")]
    public async Task GOOD_StubRate_MakesRoundingCasesCheapToAdd(string usdAmount, string rate, string expected)
    {
        // ✅ Hız yalnızca konfor değildir: test ucuz olunca DAHA ÇOK örnek yazılır.
        //    Bu 5 satır gerçek servisle 1,5 saniye sürerdi ve kuru zaten seçemezdik.
        //
        // Not: değerler metin olarak veriliyor, çünkü attribute içinde decimal yazılamaz;
        //      double (9.99) verilseydi decimal'e çevrilirken küsurat hatası oluşurdu.
        var converter = new PriceConverter(new StubExchangeRateClient(decimal.Parse(rate, CultureInfo.InvariantCulture)));

        var result = await converter.ToTryAsync(decimal.Parse(usdAmount, CultureInfo.InvariantCulture));

        result.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }
}
