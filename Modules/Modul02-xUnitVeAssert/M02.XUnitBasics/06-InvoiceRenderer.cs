using System.Globalization;
using System.Text;

namespace M02.XUnitBasics;

/// <summary>
/// SNAPSHOT (anlık görüntü) testi için tipik aday: karmaşık, çok satırlı metin çıktısı.
/// Tek tek Assert yazmak yerine tüm çıktıyı onaylanmış bir referans dosyayla karşılaştırırız.
/// </summary>
public static class InvoiceRenderer
{
    public static string Render(string customer, DateOnly issuedOn, IReadOnlyList<(string ProductCode, int Qty, decimal UnitPrice)> lines)
    {
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        var builder = new StringBuilder();

        builder.AppendLine("FATURA");
        builder.AppendLine("======");
        builder.AppendLine($"Müşteri : {customer}");
        builder.AppendLine($"Tarih   : {issuedOn.ToString("dd.MM.yyyy", culture)}");
        builder.AppendLine();
        builder.AppendLine("KOD           ADET     BİRİM      TUTAR");

        decimal total = 0;
        foreach (var (productCode, qty, unitPrice) in lines)
        {
            var lineTotal = qty * unitPrice;
            total += lineTotal;
            // DİKKAT: string.Create(culture, ...) ile kültürü AÇIKÇA veriyoruz.
            // Aksi halde çıktı, testi çalıştıran makinenin kültürüne göre değişir
            // ve snapshot testi başka bir makinede kırılır (kırılgan test!).
            builder.AppendLine(string.Create(culture,
                $"{productCode,-12} {qty,5} {unitPrice,9:N2} {lineTotal,10:N2}"));
        }

        builder.AppendLine();
        builder.AppendLine(string.Create(culture, $"TOPLAM {total,32:N2}"));
        return builder.ToString();
    }
}
