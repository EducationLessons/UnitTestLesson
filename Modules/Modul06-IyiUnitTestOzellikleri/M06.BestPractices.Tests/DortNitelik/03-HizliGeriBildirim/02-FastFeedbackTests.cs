using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 3 — HIZLI GERİ BİLDİRİM (Fast feedback)
/// Test edilen kod: aynı klasördeki 01-DiscountCode.cs
///
/// Soru: "Bu testi her kaydetmede çalıştırır mıyım?"
///
/// Yavaş test az çalıştırılır; az çalıştırılan test hatayı GEÇ haber verir.
/// Hata ne kadar geç bulunursa düzeltmesi o kadar pahalıdır.
///
/// Yavaşlığın kaynakları: gerçek zaman beklemek, disk, ağ, veritabanı.
/// Unit testte bunların hepsi kontrol edilebilir bir sahteyle değiştirilir.
///
/// Örnek: indirim kodunun süresi dolunca geçersiz olması.
/// Aynı davranış iki şekilde test ediliyor — biri saati BEKLEYEREK, diğeri saati İLERLETEREK.
/// </summary>
public class FastFeedbackTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task BAD_WaitsForTheRealClock_PaysTheWaitOnEveryRun()
    {
        // ❌ YAVAŞ: gerçek saat kullanıldığı için test kodun süresi dolana kadar BEKLEMEK zorunda.
        //    Test edilebilsin diye süre 200 ms'ye indirildi — yani test, gerçek senaryoyu
        //    (30 gün geçerli kod) hiç denemiyor.
        var validFor = TimeSpan.FromMilliseconds(200);
        var code = new DiscountCode(TimeProvider.System.GetUtcNow() + validFor, TimeProvider.System);
        var stopwatch = Stopwatch.StartNew();

        await Task.Delay(validFor + TimeSpan.FromMilliseconds(100));

        code.IsValid.Should().BeFalse();

        // Maliyetin kanıtı: bu test hiçbir zaman geçerlilik süresinden kısa süremez.
        // Böyle 500 test = dakikalarca bekleyen bir süit.
        stopwatch.Elapsed.Should().BeGreaterThan(validFor);
    }

    [Fact]
    public void GOOD_AdvancesAFakeClock_ThirtyDaysInMicroseconds()
    {
        // ✅ HIZLI: saat bizim elimizde. 30 gün beklemiyoruz, saati 30 gün ileri alıyoruz.
        //    Üstelik GERÇEK senaryoyu (30 gün geçerli kod) test ediyoruz.
        var time = new FakeTimeProvider(Start);
        var code = new DiscountCode(Start.AddDays(30), time);

        time.Advance(TimeSpan.FromDays(30));

        code.IsValid.Should().BeFalse();
    }

    [Fact]
    public void GOOD_FakeClock_AlsoReachesTheLastValidMoment()
    {
        // ✅ Hız yalnızca konfor değildir: gerçek saatle YAKALANAMAYACAK anı
        //    (bitişten 1 tick önce) kesin olarak test edebiliyoruz.
        var time = new FakeTimeProvider(Start);
        var code = new DiscountCode(Start.AddDays(30), time);

        time.Advance(TimeSpan.FromDays(30) - TimeSpan.FromTicks(1));

        code.IsValid.Should().BeTrue();
    }
}
