namespace M06.BestPractices;

/// <summary>
/// KONU 03 — "Kırılgan ve mantık yüklü testleri tanı"
///
/// Bu sınıf, testin İÇ YAPIYA mı yoksa DAVRANIŞA mı bağlandığını
/// göstermek için iki farklı erişim yolu sunar.
/// </summary>
public sealed class ShoppingBasket
{
    // İç temsil (implementation detail). Yarın List yerine başka bir yapı olabilir.
    private readonly List<(string Sku, int Quantity)> _items = [];

    /// <summary>DAVRANIŞ: sepete ürün eklenir.</summary>
    public void Add(string sku, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var index = _items.FindIndex(x => x.Sku == sku);
        if (index >= 0)
        {
            _items[index] = (sku, _items[index].Quantity + quantity);
            return;
        }

        _items.Add((sku, quantity));
    }

    /// <summary>DAVRANIŞ: sepetteki toplam adet.</summary>
    public int TotalQuantity => _items.Sum(x => x.Quantity);

    /// <summary>DAVRANIŞ: belirli bir SKU için adet (yoksa 0).</summary>
    public int QuantityOf(string sku) =>
        _items.Where(x => x.Sku == sku).Sum(x => x.Quantity);

    /// <summary>DAVRANIŞ: farklı ürün sayısı.</summary>
    public int DistinctItemCount => _items.Count;
}
