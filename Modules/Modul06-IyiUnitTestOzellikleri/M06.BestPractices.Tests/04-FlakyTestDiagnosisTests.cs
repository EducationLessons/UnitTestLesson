using System.Globalization;
using FluentAssertions;
using M06.BestPractices.Flaky;
using Microsoft.Extensions.Time.Testing;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 05 — "Kararsız (flaky) testleri teşhis et — asla yeniden deneyerek yeşile çevirme"
///
/// Aynı kod üzerinde bazen geçen bazen kırılan bir test, TÜM test paketine olan
/// güveni yok eder: ekip kırmızıyı görmezden gelmeyi öğrenir.
///
/// Bu dosyanın KURALI: burada gerçekten kararsız test YOKTUR.
///   • BAD_ testler, kararsızlığın KÖK NEDENİNİ deterministik olarak KANITLAR
///     (ör. aynı girdi, iki kültür, iki farklı çıktı).
///   • GOOD_ testler, kök nedeni ortadan kaldıran kararlı sürümdür.
///
/// Teşhis adımları:
///   1. Tekrarla:   dotnet test --filter "FullyQualifiedName~X" komutunu döngüde çalıştır.
///   2. Sabitle:    seed'i, saati, kültürü sabitle; hata kayboluyorsa kök neden oradadır.
///   3. Ayır:       testi TEK BAŞINA ve PARALEL çalıştır; fark varsa paylaşılan durum vardır
///                  (bkz. KONU 04 — <c>OrderIndependenceTests</c>).
///   4. Düzelt:     TimeProvider, izolasyon, sınırlı bekleme.
///   5. Düzeltemiyorsan KARANTİNAYA al — sessizce Skip etme, silme.
///
/// Otomatik "retry" (ör. CI'da 3 kez dene) belirtiyi RAPORLAR, çözmez:
/// üretimdeki gerçek bir yarış durumunu (race condition) da yeşile boyar.
/// </summary>
public class FlakyTestDiagnosisTests
{
    private static readonly DateTimeOffset CampaignStart = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CampaignEnd = new(2026, 11, 8, 0, 0, 0, TimeSpan.Zero);

    // ---------------------------------------------------------------------
    // Sebep 1 — ZAMAN: DateTime.Now, saat dilimi, yaz saati
    // ---------------------------------------------------------------------

    // KARARSIZ SÜRÜM (çalıştırılmıyor, sadece gösterim):
    //
    //   [Fact]
    //   public void Campaign_IsOpen_Today()
    //   {
    //       var sut = new CampaignWindow(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(6), TimeProvider.System);
    //       sut.IsOpen.Should().BeTrue();   // kampanya bitiş gününde / saat dilimi sınırında kırılır
    //   }

    [Fact]
    public void BAD_SameInstant_IsADifferentCalendarDay_InDifferentTimeZones()
    {
        // Kök nedenin KANITI: aynı an, İstanbul'da 1 Kasım, UTC'de 31 Ekim.
        // "Bugün kampanya açık mı?" sorusu DateTime.Now ile sorulursa,
        // cevap testin hangi makinede çalıştığına bağlıdır.
        var instant = new DateTimeOffset(2026, 10, 31, 22, 30, 0, TimeSpan.Zero);
        var istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        var utcDay = instant.UtcDateTime.Date;
        var istanbulDay = TimeZoneInfo.ConvertTime(instant, istanbul).Date;

        istanbulDay.Should().NotBe(utcDay);
    }

    [Theory]
    [InlineData(-1, false)]   // başlangıçtan 1 tick önce → kapalı
    [InlineData(0, true)]     // tam başlangıç anı → açık (sınır dahil)
    public void GOOD_CampaignWindow_UsesControlledClock_AtTheStartBoundary(long ticksFromStart, bool expected)
    {
        // Arrange — saat TEST tarafından belirleniyor; makine ve saat dilimi önemsiz.
        var clock = new FakeTimeProvider(CampaignStart.AddTicks(ticksFromStart));
        var sut = new CampaignWindow(CampaignStart, CampaignEnd, clock);

        // Act + Assert
        sut.IsOpen.Should().Be(expected);
    }

    [Fact]
    public void GOOD_CampaignWindow_ClosesExactlyAtTheEnd()
    {
        var clock = new FakeTimeProvider(CampaignEnd.AddTicks(-1));
        var sut = new CampaignWindow(CampaignStart, CampaignEnd, clock);
        sut.IsOpen.Should().BeTrue();

        clock.Advance(TimeSpan.FromTicks(1));

        sut.IsOpen.Should().BeFalse("bitiş anı hariçtir");
    }

    // ---------------------------------------------------------------------
    // Sebep 2 — KÜLTÜR: CurrentCulture'a bağlı biçimlendirme
    // ---------------------------------------------------------------------

    [Fact]
    public void BAD_SameAmount_FormatsDifferently_PerCulture()
    {
        // Kök nedenin KANITI: aynı sayı, iki kültür, iki farklı metin.
        // amount.ToString("N2") (kültürsüz) yazan bir test, geliştiricinin
        // tr-TR makinesinde geçer, en-US CI ajanında kırılır.
        var turkish = PriceLabel.Format(1_234.5m, CultureInfo.GetCultureInfo("tr-TR"));
        var english = PriceLabel.Format(1_234.5m, CultureInfo.GetCultureInfo("en-US"));

        turkish.Should().Be("1.234,50");
        english.Should().Be("1,234.50");
        turkish.Should().NotBe(english);
    }

    [Fact]
    public void GOOD_PriceLabel_PassesExplicitCulture()
    {
        // Kültür açıkça veriliyor → sonuç her makinede aynı.
        PriceLabel.Format(99.9m, CultureInfo.GetCultureInfo("tr-TR")).Should().Be("99,90");
    }

    // ---------------------------------------------------------------------
    // Sebep 3 — SEED'SİZ RASTGELE VERİ
    // ---------------------------------------------------------------------

    [Fact]
    public void GOOD_SameSeed_ReproducesTheSameSequence()
    {
        // Arrange — iki üretici, AYNI seed.
        const int seed = 20261118;
        var first = new CouponCodeGenerator(new Random(seed));
        var second = new CouponCodeGenerator(new Random(seed));

        // Act
        var firstRun = Enumerable.Range(0, 20).Select(_ => first.Next()).ToList();
        var secondRun = Enumerable.Range(0, 20).Select(_ => second.Next()).ToList();

        // Assert — kırılan bir senaryo, seed loglanarak BİREBİR tekrar üretilebilir.
        secondRun.Should().Equal(firstRun);
    }

    [Fact]
    public void GOOD_SeededGenerator_NeverProducesAmbiguousCharacters()
    {
        // Seed'li ama GENİŞ örneklem: kural her üretilen değerde doğrulanır.
        var sut = new CouponCodeGenerator(new Random(42));

        char[] ambiguous = ['O', '0', 'I', '1'];
        var codes = Enumerable.Range(0, 1_000).Select(_ => sut.Next());

        codes.Should().OnlyContain(code => code.IndexOfAny(ambiguous) < 0);
    }

    // ---------------------------------------------------------------------
    // Sebep 4 — GÖZLEMLENEBİLİR KOŞUL YERİNE SABİT BEKLEME
    // ---------------------------------------------------------------------

    // KARARSIZ SÜRÜM (çalıştırılmıyor, sadece gösterim):
    //
    //   job.Start();
    //   await Task.Delay(100);                 // "yeterli olur herhalde"
    //   job.IsCompleted.Should().BeTrue();     // yüklü CI makinesinde iş 100 ms'de bitmez → kırmızı

    [Fact]
    public void BAD_FixedWaitShorterThanTheWork_LeavesTheJobUnfinished()
    {
        // Kök nedenin KANITI: sabit bekleme, işin süresinden kısaysa iş BİTMEMİŞTİR.
        // Gerçek saatte bu oran makineden makineye değişir; burada saat sabit olduğu için
        // sonuç her seferinde aynıdır.
        var clock = new FakeTimeProvider(CampaignStart);
        var job = new ReportExportJob(clock, processingTime: TimeSpan.FromSeconds(2));
        job.Start();

        clock.Advance(TimeSpan.FromSeconds(1));   // "1 saniye bekledik"

        job.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task GOOD_WaitOnObservableCondition_WithABoundedTimeout()
    {
        // Arrange
        var clock = new FakeTimeProvider(CampaignStart);
        var job = new ReportExportJob(clock, processingTime: TimeSpan.FromSeconds(2));
        job.Start();

        // Act — saati test ilerletiyor; uyuma yok.
        clock.Advance(TimeSpan.FromSeconds(2));

        // Assert — gözlemlenebilir koşulu (Completion) SINIRLI süre bekle.
        // Koşul hiç gelmezse test sonsuza dek asılı kalmaz, 5 sn sonra anlamlı hatayla düşer.
        await job.Completion.WaitAsync(TimeSpan.FromSeconds(5));
        job.IsCompleted.Should().BeTrue();
    }

    // ---------------------------------------------------------------------
    // Karantina — düzeltilemeyen kararsız testi GÖRÜNÜR şekilde ayır
    // ---------------------------------------------------------------------

    /// <summary>
    /// Karantina, Skip DEĞİLDİR: test çalışmaya devam eder, ama ana CI hattı onu
    /// filtreyle dışarıda bırakır ve ayrı bir işte izlenir:
    ///
    ///   Ana hat:        dotnet test --filter "Karantina!=ISSUE-123"
    ///   Karantina işi:  dotnet test --filter "Karantina=ISSUE-123"
    ///
    /// Trait değeri, takip edilen issue'nun numarasıdır; issue kapanınca Trait kaldırılır.
    /// (Bu örnek test kasıtlı olarak kararlıdır — mekanizmayı göstermek için.)
    /// </summary>
    [Fact]
    [Trait("Karantina", "ISSUE-123")]
    public async Task Quarantined_ExportJob_CompletesUnderLoad()
    {
        var clock = new FakeTimeProvider(CampaignStart);
        var jobs = Enumerable.Range(0, 20)
            .Select(_ => new ReportExportJob(clock, TimeSpan.FromMilliseconds(500)))
            .ToList();
        jobs.ForEach(j => j.Start());

        clock.Advance(TimeSpan.FromMilliseconds(500));

        await Task.WhenAll(jobs.Select(j => j.Completion)).WaitAsync(TimeSpan.FromSeconds(5));
        jobs.Should().OnlyContain(j => j.IsCompleted);
    }
}
