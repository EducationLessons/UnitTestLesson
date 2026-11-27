using System.Globalization;

namespace M06.BestPractices;

/// <summary>Rapor numarası üretici sınırı (dikiş yeri).</summary>
public interface IReportSequence
{
    int Next();
}

/// <summary>Üretimde kullanılan, örnek başına artan sayaç.</summary>
public sealed class InMemoryReportSequence : IReportSequence
{
    private int _current;
    public int Next() => Interlocked.Increment(ref _current);
}

/// <summary>
/// KONU 08 — Legacy koddan refactor edilmiş hâli.
///
/// Değişenler:
///   ✅ zaman TimeProvider ile enjekte edildi,
///   ✅ sayaç static olmaktan çıkıp bir SINIRA (IReportSequence) dönüştü,
///   ✅ sınıf artık durumsuz (stateless) ve paralel testlere uygun.
///
/// DAVRANIŞ AYNI KALDI — bunu karakterizasyon testleri kanıtlıyor.
/// </summary>
public sealed class ReportGenerator(TimeProvider timeProvider, IReportSequence sequence)
{
    /// <summary>
    /// Rapor kültürü AÇIKÇA belirlenir.
    ///
    /// NEDEN? ToUpperInvariant() Türkçe 'ı' harfini 'I' yapmaz; tr-TR kültürü yapar.
    /// 'i' harfi de farklıdır: ToUpperInvariant() 'I', tr-TR kültürü 'İ' verir.
    /// Aynı şekilde ondalık ayıracı da kültüre göre "," veya "." olur.
    /// Kültürü sabitlemezseniz test SİZİN makinenizde geçer, CI'da kırılır —
    /// klasik bir "flaky test" kaynağıdır.
    /// </summary>
    private static readonly CultureInfo ReportCulture = CultureInfo.GetCultureInfo("tr-TR");

    public string Generate(string title, decimal total)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var stamp = timeProvider.GetLocalNow().ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var number = sequence.Next();

        return string.Create(
            ReportCulture,
            $"{stamp}-{number:D4} | {title.ToUpper(ReportCulture)} | {total:0.00}");
    }
}
