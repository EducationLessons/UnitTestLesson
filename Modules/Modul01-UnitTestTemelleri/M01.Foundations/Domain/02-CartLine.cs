namespace M01.Foundations.Domain;

/// <summary>
/// Sepetteki tek bir satır. Sadece veri taşır, davranış barındırmaz.
/// </summary>
/// <param name="ProductCode">Ürün kodu.</param>
/// <param name="UnitPrice">Birim fiyat (KDV hariç).</param>
/// <param name="Quantity">Adet.</param>
public sealed record CartLine(string ProductCode, decimal UnitPrice, int Quantity)
{
    /// <summary>Satır toplamı = birim fiyat * adet.</summary>
    public decimal LineTotal => UnitPrice * Quantity;
}
