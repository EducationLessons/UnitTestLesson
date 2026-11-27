using System.Reflection;
using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 10 — "Verify ile snapshot (anlık görüntü) testi"
///
/// Snapshot testinin fikri basittir:
///   1) Çıktıyı serileştir,
///   2) ONAYLANMIŞ bir referans dosyayla (.verified.txt) karşılaştır,
///   3) Fark varsa test kırılır; yeni çıktı BİLİNÇLİ olarak onaylanana kadar geçmez.
///
/// Gerçek projelerde Verify (VerifyTests/Verify) kütüphanesi kullanılır ve
/// bu akışı .received/.verified dosya çifti + diff aracıyla otomatikleştirir.
/// Burada bağımlılık eklemeden MEKANİZMAYI göstermek için elle yazıyoruz.
///
/// ALTIN KURAL: Snapshot'ları asla körlemesine onaylamayın; onay bir KOD İNCELEMESİDİR.
/// Ayrıca tarih/GUID gibi oynak (volatile) değerleri normalize edin — yoksa test
/// her çalıştırmada kırılır.
/// </summary>
public class SnapshotTests
{
    [Fact]
    public void Render_ProducesApprovedInvoiceLayout()
    {
        // Arrange — oynak değer YOK: tarih sabit veriliyor (normalizasyon).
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

        // Assert — onaylanmış referansla karşılaştır.
        AssertMatchesSnapshot("Invoice.verified.txt", rendered);
    }

    /// <summary>
    /// Küçük bir "el yapımı Verify". Referans dosya yoksa .received dosyası yazar
    /// ve testi kırar — böylece geliştirici çıktıyı inceleyip onaylayabilir.
    /// </summary>
    private static void AssertMatchesSnapshot(string fileName, string actual)
    {
        var baseDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        var snapshotPath = Path.Combine(baseDirectory, "Snapshots", fileName);

        // Satır sonlarını normalize et: Windows (CRLF) ve Linux (LF) farkı
        // testi kırmamalı — bu da bir "oynak değer" normalizasyonudur.
        static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

        if (!File.Exists(snapshotPath))
        {
            var receivedPath = snapshotPath.Replace(".verified.txt", ".received.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(receivedPath)!);
            File.WriteAllText(receivedPath, actual);
            Assert.Fail(
                $"Onaylanmış snapshot bulunamadı. Çıktıyı inceleyin ve onaylayın: {receivedPath}");
        }

        var expected = File.ReadAllText(snapshotPath);
        Assert.Equal(Normalize(expected), Normalize(actual));
    }
}
