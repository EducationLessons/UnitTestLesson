namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 3 — HIZLI GERİ BİLDİRİM için test edilecek kod. Testi: aynı klasördeki 02 numaralı dosya.
///
/// Süresi dolunca geçersiz olan indirim kodu.
/// Saat DIŞARIDAN verilir (TimeProvider): test, süreyi beklemek yerine
/// saati ileri alabilir.
/// </summary>
public sealed class DiscountCode(DateTimeOffset expiresAt, TimeProvider time)
{
    /// <summary>Kod, bitiş anına KADAR geçerlidir; bitiş anında artık geçersizdir.</summary>
    public bool IsValid => time.GetUtcNow() < expiresAt;
}
public sealed class BuggyDiscountCode(DateTimeOffset expiresAt)
{
    /// <summary>Kod, bitiş anına KADAR geçerlidir; bitiş anında artık geçersizdir.</summary>
    public bool IsValid => DateTimeOffset.UtcNow < expiresAt;
}
