using NLayer.Core;

namespace NLayer.Service.Tests.Builders;

/// <summary>
/// Category entity için Test Builder Pattern implementasyonu
/// </summary>
public class CategoryBuilder
{
    private int _id = 1;
    private string _name = "Test Category";
    private ICollection<Product> _products = new List<Product>();
    private DateTime _createdDate = DateTime.Now;
    private DateTime? _updatedDate = null;

    public CategoryBuilder()
    {
    }

    public CategoryBuilder WithId(int id)
    {
        _id = id;
        return this;
    }

    public CategoryBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public CategoryBuilder WithProducts(ICollection<Product> products)
    {
        _products = products;
        return this;
    }

    public CategoryBuilder WithCreatedDate(DateTime createdDate)
    {
        _createdDate = createdDate;
        return this;
    }

    public CategoryBuilder WithUpdatedDate(DateTime? updatedDate)
    {
        _updatedDate = updatedDate;
        return this;
    }

    /// <summary>
    /// Kategori için ürün ekler
    /// </summary>
    public CategoryBuilder AddProduct(Product product)
    {
        _products.Add(product);
        return this;
    }

    public Category Build()
    {
        var category = new Category
        {
            Id = _id,
            Name = _name,
            Products = _products,
            CreatedDate = _createdDate,
            UpdatedDate = _updatedDate
        };

        return category;
    }

    public static CategoryBuilder NewCategory()
    {
        return new CategoryBuilder();
    }
}
