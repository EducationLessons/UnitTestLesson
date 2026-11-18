namespace M07.WebApp.Domain;

/// <summary>
/// KONU 09 — "İş kurallarını web katmanının ALTINDA test edin"
///
/// En yüksek değerli unit testler burada yazılır: web'e, HTTP'ye, MVC'ye
/// hiç bağımlılığı olmayan saf iş kuralları.
/// Controller testleri ise yalnızca HTTP SÖZLEŞMESİNİ doğrular.
/// </summary>
public static class PricingRules
{
    /// <summary>Bir ürün fiyatının kabul edilebilir üst sınırı.</summary>
    public const decimal MaxPrice = 1_000_000m;

    /// <summary>Fiyat artışının tek seferde geçemeyeceği oran.</summary>
    public const decimal MaxIncreaseRate = 0.50m;

    /// <summary>
    /// Yeni fiyat kabul edilebilir mi?
    /// Kural: fiyat pozitif olmalı, üst sınırı aşmamalı ve
    /// mevcut fiyatın %50'sinden fazla artmamalıdır.
    /// </summary>
    public static bool CanChangePrice(decimal currentPrice, decimal newPrice, out string? reason)
    {
        if (newPrice <= 0)
        {
            reason = "Fiyat pozitif olmalıdır.";
            return false;
        }

        if (newPrice > MaxPrice)
        {
            reason = $"Fiyat {MaxPrice:0} üzerinde olamaz.";
            return false;
        }

        if (currentPrice > 0 && newPrice > currentPrice * (1 + MaxIncreaseRate))
        {
            reason = "Tek seferde %50'den fazla zam yapılamaz.";
            return false;
        }

        reason = null;
        return true;
    }
}
