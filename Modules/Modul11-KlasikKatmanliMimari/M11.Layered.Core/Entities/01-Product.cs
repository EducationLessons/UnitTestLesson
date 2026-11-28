namespace M11.Layered.Core.Entities;

/// <summary>
/// ANEMİK MODEL — Ürün.
/// Sadece veri taşır: her alanın public setter'ı var, hiçbir kural yok.
/// "Stok eksiye düşemez" kuralı burada DEĞİL, OrderService'te yaşar.
/// Herhangi bir kod Stock = -5 yazabilir; varlık kendini korumaz.
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}
