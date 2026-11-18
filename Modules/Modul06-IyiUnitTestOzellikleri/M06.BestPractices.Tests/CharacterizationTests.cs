using FluentAssertions;
using M06.BestPractices;
using Microsoft.Extensions.Time.Testing;

namespace M06.BestPractices.Tests;

/// <summary>
/// KONU 08 — "Legacy kodu güvenle test altına al"
///
/// KARAKTERİZASYON TESTİ (characterization / golden master):
/// Kodun NE YAPMASI GEREKTİĞİNİ değil, ŞU AN NE YAPTIĞINI kayıt altına alır.
/// Amacı doğruluk değil, DEĞİŞİMİ FARK ETMEKTİR.
///
/// Sıra:
///   1) Mevcut davranışı karakterize et (aşağıdaki ilk test),
///   2) Zaman/IO/static gibi yerlere dikiş yeri aç,
///   3) Küçük adımlarla refactor et; karakterizasyon testleri YEŞİL kalsın,
///   4) Artık güvendeyken davranışı değiştir.
/// </summary>
public class CharacterizationTests
{
    /// <summary>Refactor edilmiş sınıfın, legacy ile AYNI biçimi ürettiğini kanıtlar.</summary>
    [Fact]
    public void RefactoredGenerator_ProducesTheSameFormatAsLegacy()
    {
        // Adım 1: legacy'nin ürettiği biçimi "altın kopya" olarak kaydettik:
        //   yyyyMMdd-NNNN | BAŞLIK (BÜYÜK HARF) | tutar (2 hane)
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 12, 0, 0, TimeSpan.Zero));
        var sut = new ReportGenerator(clock, new InMemoryReportSequence());

        var line = sut.Generate("mart raporu", 1_234.5m);

        line.Should().Be("20260314-0001 | MART RAPORU | 1234,50");
    }

    [Fact]
    public void RefactoredGenerator_IncrementsSequencePerInstance()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 12, 0, 0, TimeSpan.Zero));
        var sut = new ReportGenerator(clock, new InMemoryReportSequence());

        sut.Generate("A", 1m).Should().Contain("-0001 |");
        sut.Generate("B", 1m).Should().Contain("-0002 |");
        sut.Generate("C", 1m).Should().Contain("-0003 |");
    }

    [Fact]
    public void RefactoredGenerator_IsNowSafeToRunInParallel()
    {
        // Refactoring'in ASIL KAZANCI: artık her test kendi örneğini kurabiliyor,
        // static durum yok, paralellik kapatılmak zorunda değil.
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 12, 0, 0, TimeSpan.Zero));

        var results = new System.Collections.Concurrent.ConcurrentBag<string>();

        Parallel.For(0, 50, _ =>
        {
            var isolated = new ReportGenerator(clock, new InMemoryReportSequence());
            results.Add(isolated.Generate("Paralel", 1m));
        });

        // Her örnek kendi sayacına sahip olduğu için hepsi -0001 üretir.
        results.Should().HaveCount(50).And.OnlyContain(x => x.Contains("-0001 |"));
    }

    [Fact]
    public void RefactoredGenerator_RejectsBlankTitle()
    {
        // Refactoring sırasında EKLENEN yeni davranış da açıkça test edilir.
        var sut = new ReportGenerator(TimeProvider.System, new InMemoryReportSequence());

        var act = () => sut.Generate("  ", 1m);

        act.Should().Throw<ArgumentException>();
    }
}
