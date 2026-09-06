namespace M06.BestPractices.Legacy;

/// <summary>
/// KONU 07 — "Legacy kodu güvenle test altına almak" (BAŞLANGIÇ NOKTASI)
///
/// Bu sınıf tipik bir "eski kod"tur:
///   • static, DEĞİŞEBİLİR durum (_runCount) → testler birbirini etkiler,
///   • DateTime.Now → deterministik değil,
///   • karışık sorumluluklar → biçimlendirme + numaralandırma + iş kuralı.
///
/// Stratejimiz:
///   1) KARAKTERİZASYON TESTİ yaz (mevcut davranışı olduğu gibi kayıt altına al),
///   2) DİKİŞ YERİ (seam) aç — zamanı ve sayacı dışarı çıkar,
///   3) küçük adımlarla refactor et; testler yeşil kalsın.
///
/// Bkz. <see cref="M06.BestPractices.ReportGenerator"/> — 2. ve 3. adımın sonucu.
/// </summary>
public sealed class LegacyReportGenerator
{
    // ❌ static mutable durum: sıra bağımlılığının bir numaralı kaynağı.
    private static int _runCount;

    public string Generate(string title, decimal total)
    {
        _runCount++;

        // ❌ Gizli zaman bağımlılığı.
        var stamp = DateTime.Now.ToString("yyyyMMdd");

        return $"{stamp}-{_runCount:D4} | {title.ToUpperInvariant()} | {total:0.00}";
    }

    /// <summary>Testlerin sayacı sıfırlayabilmesi için açılan geçici kapı.</summary>
    public static void ResetCounterForTests() => _runCount = 0;
}
