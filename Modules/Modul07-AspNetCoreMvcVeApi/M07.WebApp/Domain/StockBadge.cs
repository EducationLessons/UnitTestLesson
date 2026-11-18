namespace M07.WebApp.Domain;

/// <summary>
/// KONU 10 — "TDD'yi bir tasarım geri bildirim döngüsü olarak kullan"
///
/// Bu sınıf TDD ile, adım adım yazıldı. Sıra şuydu:
///
///   🔴 RED    : "Stok 0 ise 'Tükendi' yazsın" testini yaz → derlenmiyor/kırık.
///   🟢 GREEN  : En küçük çözümü yaz  →  return "Tükendi";
///   🔴 RED    : "Stok 3 ise 'Son 3 ürün'" testini ekle → kırıldı.
///   🟢 GREEN  : if (stock == 0) ... else return $"Son {stock} ürün";
///   🔴 RED    : "Stok 50 ise 'Stokta'" testini ekle → kırıldı.
///   🟢 GREEN  : eşik kontrolünü ekle.
///   🔵 REFACTOR: switch ifadesine dönüştür; testler yeşil kaldı.
///
/// TDD'nin asıl kazancı test değil, TASARIM GERİ BİLDİRİMİDİR:
/// testi yazmakta zorlanıyorsanız, API'niz kullanışsız demektir.
/// </summary>
public static class StockBadge
{
    /// <summary>Bu adedin altındaki stoklar "aciliyet" mesajı gösterir.</summary>
    public const int UrgencyThreshold = 5;

    public static string For(int stock) => stock switch
    {
        < 0 => throw new ArgumentOutOfRangeException(nameof(stock), "Stok negatif olamaz."),
        0 => "Tükendi",
        < UrgencyThreshold => $"Son {stock} ürün",
        _ => "Stokta",
    };
}
