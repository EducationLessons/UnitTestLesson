namespace M02.XUnitBasics;

/// <summary>
/// Koleksiyon assert'lerini (Contains, Empty, Single, All, Collection) göstermek için
/// kullandığımız basit bir katalog.
/// </summary>
public sealed class Catalog
{
    private readonly Dictionary<string, Product> _products = [];

    public void Add(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        _products[product.ProductCode] = product;
    }

    /// <summary>Bulunamazsa null döner (Assert.Null / Assert.NotNull örneği).</summary>
    public Product? Find(string productCode) => _products.GetValueOrDefault(productCode);

    /// <summary>Stokta olan ürünler, isme göre sıralı.</summary>
    public IReadOnlyList<Product> InStock() =>
        _products.Values.Where(p => p.Stock > 0).OrderBy(p => p.Name).ToList();

    public IReadOnlyCollection<Product> All => _products.Values;
}
