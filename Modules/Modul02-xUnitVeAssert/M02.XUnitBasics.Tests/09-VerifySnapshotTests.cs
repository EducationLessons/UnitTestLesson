using System.Runtime.CompilerServices;
using DiffEngine;
using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 10 (devam) — Aynı fikir, GERÇEK kütüphaneyle: Verify (VerifyTests/Verify).
///
/// Önce 08-SnapshotTests.cs'teki EL YAPIMI hâli inceleyin: çıktıyı yaz, referansla karşılaştır,
/// referans yoksa .received dosyası bırak. Verify bu döngünün TAMAMINI otomatikleştirir:
///   1) İlk çalıştırmada {Sınıf}.{Metot}.received.txt üretir ve testi KIRAR.
///   2) Siz içeriği inceleyip .verified.txt olarak kabul edersiniz (dosyayı yeniden adlandırın
///      ya da diff aracında "accept" deyin). .verified dosyaları kaynak kontrole girer.
///   3) Sonraki çalıştırmalarda fark varsa test kırılır ve diff aracı farkı gösterir.
///
/// Nesne verdiğinizde Verify onu okunaklı, JSON-benzeri bir metne SERİLEŞTİRİR.
/// Guid ve DateTime gibi OYNAK değerleri varsayılan olarak "Guid_1", "DateTime_1" gibi
/// yer tutuculara çevirir (scrubbing) — el yapımı hâlde bunu kendimiz yapmak zorundaydık.
///
/// ALTIN KURAL değişmedi: snapshot'ı körlemesine onaylamayın; onay bir KOD İNCELEMESİDİR.
/// </summary>
public class VerifySnapshotTests
{
    /// <summary>Verify dosyalarını el yapımı snapshot'lardan ayrı bir klasörde tutuyoruz.</summary>
    private const string SnapshotDirectory = "Snapshots/Verify";

    [Fact]
    public Task Render_InvoiceText_MatchesVerifiedSnapshot()
    {
        // Arrange — tarih sabit: metin çıktısında scrubbing yok, normalizasyonu biz yapıyoruz.
        var lines = new List<(string, int, decimal)>
        {
            ("KLAVYE-01", 2, 750m),
            ("MOUSE-01", 1, 250m),
            ("MONITOR-27", 1, 5_000m),
        };

        // Act
        var rendered = InvoiceRenderer.Render(
            customer: "Ada Yazılım A.Ş.",
            issuedOn: new DateOnly(2026, 3, 14),
            lines: lines);

        // Assert — tek satır: onaylanmış dosyayla karşılaştır.
        return Verify(rendered).UseDirectory(SnapshotDirectory);
    }

    [Fact]
    public Task ObjectGraph_IsSerialized_AndVolatileValuesAreScrubbed()
    {
        // Arrange — her çalıştırmada DEĞİŞEN değerler içeren bir nesne grafiği.
        var keyboard = new Product("KLAVYE-01", "Mekanik Klavye", 750m, stock: 10);
        keyboard.Reserve(2);

        var order = new
        {
            OrderId = Guid.NewGuid(),          // her seferinde farklı → Guid_1
            CreatedAt = DateTime.UtcNow,       // her seferinde farklı → DateTime_1
            Customer = "Ada Yazılım A.Ş.",
            Lines = new[]
            {
                new { keyboard.ProductCode, keyboard.Name, Quantity = 2, keyboard.Price },
            },
            RemainingStock = keyboard.Stock,
        };

        // Act + Assert — Verify nesneyi serileştirir ve oynak değerleri temizler.
        return Verify(order).UseDirectory(SnapshotDirectory);
    }

    [Fact]
    public Task CustomScrubbing_RemovesMembersAndMachineSpecificValues()
    {
        // Arrange — iş sözleşmesine ait OLMAYAN alanlar: izleme kimliği ve makine adı.
        var response = new
        {
            Status = "Approved",
            Amount = 1_250.50m,
            TraceId = Guid.NewGuid().ToString("N"), // string içinde Guid → otomatik yakalanmaz
            Machine = Environment.MachineName,      // her geliştiricide farklı
        };

        // Act + Assert
        return Verify(response)
            .IgnoreMember("TraceId")                 // alanı snapshot'tan tamamen çıkar
            .ScrubMachineName()                      // makine adını "TheMachineName" yap
            .UseDirectory(SnapshotDirectory);
    }
}

/// <summary>
/// Test derlemesi yüklenirken BİR KEZ çalışan genel Verify ayarları.
/// </summary>
public static class VerifyModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Sınıfta/CI'da diff aracı (Rider, VS Code, Beyond Compare...) otomatik açılmasın.
        // Farkı canlı göstermek isterseniz bu satırı yorum satırı yapın.
        // (CI ortamlarında Verify bunu zaten kendiliğinden kapatır.)
        DiffRunner.Disabled = true;
    }
}
