using System.Globalization;
using System.Text;

namespace M02.XUnitBasics;

/// <summary>
/// Metin assert'leri (StartsWith / Contains / Matches / StringComparison) için
/// gerçekçi bir örnek: ürün adından URL uyumlu "slug" üretir.
/// </summary>
public static class SlugGenerator
{
    // Türkçe karakterleri ASCII karşılıklarına çeviriyoruz.
    private static readonly Dictionary<char, string> TurkishMap = new()
    {
        ['ı'] = "i", ['İ'] = "i", ['ş'] = "s", ['Ş'] = "s",
        ['ğ'] = "g", ['Ğ'] = "g", ['ü'] = "u", ['Ü'] = "u",
        ['ö'] = "o", ['Ö'] = "o", ['ç'] = "c", ['Ç'] = "c",
    };

    /// <summary>"Kırmızı Ürün 5" → "urun/kirmizi-urun-5"</summary>
    public static string Create(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var builder = new StringBuilder("urun/");
        var previousWasDash = false;

        // ToLowerInvariant KULLANMIYORUZ: Türkçe 'I' problemini bilinçli olarak
        // TurkishMap ile çözüp ardından invariant küçültme yapıyoruz.
        foreach (var ch in name.Trim())
        {
            if (TurkishMap.TryGetValue(ch, out var replacement))
            {
                builder.Append(replacement);
                previousWasDash = false;
            }
            else if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLower(ch, CultureInfo.InvariantCulture));
                previousWasDash = false;
            }
            else if (!previousWasDash)
            {
                builder.Append('-');
                previousWasDash = true;
            }
        }

        return builder.ToString().TrimEnd('-');
    }
}
