using NLayer.Core;

namespace NLayer.Service.Tests.Builders;

/// <summary>
/// Product entity için Test Builder Pattern implementasyonu
/// Bu pattern, test verilerinin kolay ve okunabilir ?ekilde olu?turulmas?n? sa?lar
/// 
/// Avantajlar?:
/// 1. Test kodlar?n?n okunabilirli?ini art?r?r
/// 2. Varsay?lan de?erler sa?lar, sadece önemli olanlar? de?i?tirirsiniz
/// 3. Karma??k nesne yap?lar?n?n olu?turulmas?n? kolayla?t?r?r
/// 4. Test kodlar?nda tekrar? azalt?r
/// </summary>
public class ProductBuilder
{
    private int _id = 1;
    private string _name = "Test Product";
    private int _stock = 10;
    private decimal _price = 100.00m;
    private int _categoryId = 1;
    private Category _category;
    private ProductFeature _productFeature;
    private DateTime _createdDate = DateTime.Now;
    private DateTime? _updatedDate = null;

    /// <summary>
    /// Builder'? varsay?lan de?erlerle ba?lat?r
    /// </summary>
    public ProductBuilder()
    {
    }

    /// <summary>
    /// Product ID'sini ayarlar
    /// </summary>
    public ProductBuilder WithId(int id)
    {
        _id = id;
        return this;
    }

    /// <summary>
    /// Product ad?n? ayarlar
    /// </summary>
    public ProductBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    /// <summary>
    /// Stok miktar?n? ayarlar
    /// </summary>
    public ProductBuilder WithStock(int stock)
    {
        _stock = stock;
        return this;
    }

    /// <summary>
    /// Ürün fiyat?n? ayarlar
    /// </summary>
    public ProductBuilder WithPrice(decimal price)
    {
        _price = price;
        return this;
    }

    /// <summary>
    /// Kategori ID'sini ayarlar
    /// </summary>
    public ProductBuilder WithCategoryId(int categoryId)
    {
        _categoryId = categoryId;
        return this;
    }

    /// <summary>
    /// Category entity'sini ayarlar
    /// </summary>
    public ProductBuilder WithCategory(Category category)
    {
        _category = category;
        if (category != null)
        {
            _categoryId = category.Id;
        }
        return this;
    }

    /// <summary>
    /// ProductFeature'? ayarlar
    /// </summary>
    public ProductBuilder WithProductFeature(ProductFeature productFeature)
    {
        _productFeature = productFeature;
        return this;
    }

    /// <summary>
    /// Olu?turulma tarihini ayarlar
    /// </summary>
    public ProductBuilder WithCreatedDate(DateTime createdDate)
    {
        _createdDate = createdDate;
        return this;
    }

    /// <summary>
    /// Güncellenme tarihini ayarlar
    /// </summary>
    public ProductBuilder WithUpdatedDate(DateTime? updatedDate)
    {
        _updatedDate = updatedDate;
        return this;
    }

    /// <summary>
    /// Stokta olmayan bir ürün olu?turur (stock = 0)
    /// </summary>
    public ProductBuilder OutOfStock()
    {
        _stock = 0;
        return this;
    }

    /// <summary>
    /// Dü?ük stoklu bir ürün olu?turur (stock = 1-5 aras?)
    /// </summary>
    public ProductBuilder LowStock()
    {
        _stock = 3;
        return this;
    }

    /// <summary>
    /// Yüksek fiyatl? bir ürün olu?turur (price > 1000)
    /// </summary>
    public ProductBuilder Expensive()
    {
        _price = 1500.00m;
        return this;
    }

    /// <summary>
    /// Ucuz bir ürün olu?turur (price < 50)
    /// </summary>
    public ProductBuilder Cheap()
    {
        _price = 25.00m;
        return this;
    }

    /// <summary>
    /// Builder'dan Product nesnesi olu?turur
    /// </summary>
    public Product Build()
    {
        var product = new Product
        {
            Id = _id,
            Name = _name,
            Stock = _stock,
            Price = _price,
            CategoryId = _categoryId,
            Category = _category,
            ProductFeature = _productFeature,
            CreatedDate = _createdDate,
            UpdatedDate = _updatedDate
        };

        return product;
    }

    /// <summary>
    /// Birden fazla Product nesnesi olu?turur
    /// </summary>
    public List<Product> BuildList(int count)
    {
        var products = new List<Product>();
        for (int i = 0; i < count; i++)
        {
            products.Add(
                WithId(_id + i)
                .WithName($"{_name} {i + 1}")
                .Build()
            );
        }
        return products;
    }

    /// <summary>
    /// Statik factory method - yeni bir builder ba?lat?r
    /// </summary>
    public static ProductBuilder NewProduct()
    {
        return new ProductBuilder();
    }
}
