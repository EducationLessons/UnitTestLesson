namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 1 — REGRESYON KORUMASI için ikinci örnek. Testi: aynı klasördeki 04 numaralı dosya.
///
/// Kural: sipariş toplamı = her satır için (birim fiyat × adet) toplamı.
/// </summary>
public sealed record OrderLine(string ProductCode, decimal UnitPrice, int Quantity);

public sealed record OrderSummary(int LineCount, decimal Total);

public static class OrderSummaryCalculator
{
    public static OrderSummary Summarize(params OrderLine[] lines) =>
        new(lines.Length, lines.Sum(line => line.UnitPrice * line.Quantity));
}

/// <summary>
/// Aynı hesaplayıcının HATALI sürümü: adet çarpımı unutulmuş.
/// 3 adet alan müşteriden 1 adet parası isteniyor.
///
/// Bu sınıf yalnızca ders içindir: "hangi test bu hatayı yakalar?" sorusunu
/// somut olarak göstermek için var.
/// </summary>
public static class BuggyOrderSummaryCalculator
{
    public static OrderSummary Summarize(params OrderLine[] lines) =>
        new(lines.Length, lines.Sum(line => line.UnitPrice)); // ❌ doğrusu: UnitPrice * Quantity
}
