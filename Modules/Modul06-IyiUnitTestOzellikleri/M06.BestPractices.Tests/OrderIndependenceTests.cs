using FluentAssertions;
using M06.BestPractices;
using Microsoft.Extensions.Time.Testing;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 04 — "Sıra bağımlılığını ortadan kaldır"
///
/// Her test:
///   • TEK BAŞINA,
///   • HERHANGİ BİR SIRADA,
///   • ve izin verilen yerde PARALEL
/// çalıştığında geçmelidir.
///
/// Gerekli koşullar:
///   1. Her testte taze durum,
///   2. Paylaşılan değişebilir global yok,
///   3. Benzersiz veritabanı anahtarı / dosya adı,
///   4. Kontrollü saat ve rastgelelik.
/// </summary>
public class OrderIndependenceTests
{
    [Fact]
    public void GOOD_FreshStatePerTest_A()
    {
        // Her test kendi ReportGenerator'ını kuruyor → hiçbir sıra bağımlılığı yok.
        var sut = new ReportGenerator(
            new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 9, 0, 0, TimeSpan.Zero)),
            new InMemoryReportSequence());

        sut.Generate("Aylık Satış", 1_500m).Should().Be("20260314-0001 | AYLIK SATIŞ | 1500,00");
    }

    [Fact]
    public void GOOD_FreshStatePerTest_B()
    {
        // Bu test A'dan ÖNCE de SONRA da çalışsa aynı sonucu verir.
        var sut = new ReportGenerator(
            new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 9, 0, 0, TimeSpan.Zero)),
            new InMemoryReportSequence());

        sut.Generate("Aylık Satış", 1_500m).Should().Be("20260314-0001 | AYLIK SATIŞ | 1500,00");
    }

    [Fact]
    public void GOOD_UniqueResourceNamesPreventCollisions()
    {
        // Dosya/tablo/kuyruk gibi paylaşılan kaynaklar için benzersiz ad üretin.
        var first = $"rapor-{Guid.NewGuid():N}.csv";
        var second = $"rapor-{Guid.NewGuid():N}.csv";

        first.Should().NotBe(second);
    }

    [Fact]
    public void GOOD_ControlledClockRemovesTimeFlakiness()
    {
        // Gerçek saat kullanan bir test, gece yarısı veya yaz saati geçişinde kırılır.
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero));
        var sut = new ReportGenerator(clock, new InMemoryReportSequence());

        var before = sut.Generate("Yıl Sonu", 10m);
        clock.Advance(TimeSpan.FromSeconds(1));
        var after = sut.Generate("Yıl Başı", 10m);

        before.Should().StartWith("20261231");
        after.Should().StartWith("20270101");
    }
}

/// <summary>
/// Bu sınıf, static durumun neden tehlikeli olduğunu gösteriyor.
/// Testler kendi aralarında SIRA BAĞIMLI olmasın diye sayacı her testte
/// sıfırlamak ZORUNDAYIZ — bu, kokunun (code smell) ta kendisidir.
///
/// Ayrıca sınıfı paralellikten çıkarmamız gerekti; yani süiti YAVAŞLATTIK.
/// Çözüm testte değil, TASARIMDA: bkz. <see cref="ReportGenerator"/>.
/// </summary>
[CollectionDefinition("Legacy Static Durum", DisableParallelization = true)]
public sealed class LegacyStaticCollection;

[Collection("Legacy Static Durum")]
public class LegacyStaticStateTests : IDisposable
{
    public LegacyStaticStateTests() => Legacy.LegacyReportGenerator.ResetCounterForTests();

    public void Dispose()
    {
        Legacy.LegacyReportGenerator.ResetCounterForTests();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void FirstCall_UsesSequenceNumberOne()
    {
        var sut = new Legacy.LegacyReportGenerator();

        sut.Generate("Rapor", 1m).Should().Contain("-0001 |");
    }

    [Fact]
    public void SecondCall_UsesSequenceNumberTwo()
    {
        var sut = new Legacy.LegacyReportGenerator();

        sut.Generate("Rapor", 1m);

        sut.Generate("Rapor", 1m).Should().Contain("-0002 |");
    }
}
