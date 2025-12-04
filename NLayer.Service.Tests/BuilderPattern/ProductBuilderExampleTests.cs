using FluentAssertions;
using NLayer.Core;
using NLayer.Service.Tests.Builders;

namespace NLayer.Service.Tests.BuilderPattern;

/// <summary>
/// Builder Pattern kullanarak Product entity'sinin test edilmesi
/// 
/// Builder Pattern Avantajlar?:
/// 1. Test verilerinin olu?turulmas? kolay ve okunabilir
/// 2. Sadece test için önemli olan de?erler de?i?tirilir
/// 3. Karma??k nesne yap?lar? kolayca olu?turulur
/// 4. Test kodlar?nda DRY (Don't Repeat Yourself) prensibi uygulan?r
/// </summary>
public class ProductBuilderExampleTests
{
    #region Basit Builder Kullan?m Örnekleri

    /// <summary>
    /// TEST SENARYOSU 1: Varsay?lan de?erlerle Product olu?turma
    /// Builder pattern sayesinde tüm alanlar? manuel doldurmaya gerek yok
    /// </summary>
    [Fact]
    public void Product_WithDefaultValues_ShouldBeCreatedSuccessfully()
    {
        // Arrange & Act - Builder ile varsay?lan de?erlerle ürün olu?tur
        var product = ProductBuilder.NewProduct().Build();

        // Assert
        product.Should().NotBeNull();
        product.Name.Should().Be("Test Product");
        product.Stock.Should().Be(10);
        product.Price.Should().Be(100.00m);
        product.CategoryId.Should().Be(1);
    }

    /// <summary>
    /// TEST SENARYOSU 2: Özel de?erlerle Product olu?turma
    /// Sadece de?i?tirmek istedi?iniz alanlar? belirtirsiniz
    /// </summary>
    [Fact]
    public void Product_WithCustomValues_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithId(100)
            .WithName("iPhone 15 Pro")
            .WithPrice(49999.99m)
            .WithStock(50)
            .Build();

        // Assert
        product.Id.Should().Be(100);
        product.Name.Should().Be("iPhone 15 Pro");
        product.Price.Should().Be(49999.99m);
        product.Stock.Should().Be(50);
    }

    /// <summary>
    /// TEST SENARYOSU 3: Fluent interface ile zincirleme kullan?m
    /// Builder pattern'in en güçlü yan? - okunabilir ve ak?c? kod
    /// </summary>
    [Fact]
    public void Product_WithFluentInterface_ShouldBuildCorrectly()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithName("MacBook Pro")
            .WithPrice(79999.99m)
            .WithStock(25)
            .WithCategoryId(5)
            .Build();

        // Assert
        product.Name.Should().Be("MacBook Pro");
        product.Price.Should().Be(79999.99m);
        product.Stock.Should().Be(25);
        product.CategoryId.Should().Be(5);
    }

    #endregion

    #region Özel Durumlar için Builder Metodlar?

    /// <summary>
    /// TEST SENARYOSU 4: Stokta olmayan ürün testi
    /// Builder'da özel metodlarla yayg?n senaryolar kolayca olu?turulur
    /// </summary>
    [Fact]
    public void Product_OutOfStock_ShouldHaveZeroStock()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithName("Sold Out Product")
            .OutOfStock()
            .Build();

        // Assert
        product.Stock.Should().Be(0);
        product.Name.Should().Be("Sold Out Product");
    }

    /// <summary>
    /// TEST SENARYOSU 5: Dü?ük stoklu ürün testi
    /// </summary>
    [Fact]
    public void Product_LowStock_ShouldHaveLimitedStock()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithName("Limited Edition")
            .LowStock()
            .Build();

        // Assert
        product.Stock.Should().BeLessThan(10);
        product.Stock.Should().BeGreaterThan(0);
    }

    /// <summary>
    /// TEST SENARYOSU 6: Pahal? ürün testi
    /// </summary>
    [Fact]
    public void Product_Expensive_ShouldHaveHighPrice()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithName("Luxury Watch")
            .Expensive()
            .Build();

        // Assert
        product.Price.Should().BeGreaterThan(1000m);
    }

    /// <summary>
    /// TEST SENARYOSU 7: Ucuz ürün testi
    /// </summary>
    [Fact]
    public void Product_Cheap_ShouldHaveLowPrice()
    {
        // Arrange & Act
        var product = ProductBuilder.NewProduct()
            .WithName("Budget Item")
            .Cheap()
            .Build();

        // Assert
        product.Price.Should().BeLessThan(50m);
    }

    #endregion

    #region ?li?kili Nesnelerle Çal??ma

    /// <summary>
    /// TEST SENARYOSU 8: Category ile birlikte Product olu?turma
    /// Builder'lar iç içe kullan?labilir - karma??k nesne grafikleri kolayca olu?turulur
    /// </summary>
    [Fact]
    public void Product_WithCategory_ShouldHaveCorrectCategoryRelation()
    {
        // Arrange & Act - ?ç içe builder kullan?m?
        var category = CategoryBuilder.NewCategory()
            .WithId(10)
            .WithName("Electronics")
            .Build();

        var product = ProductBuilder.NewProduct()
            .WithName("Laptop")
            .WithCategory(category)
            .Build();

        // Assert
        product.Category.Should().NotBeNull();
        product.Category.Name.Should().Be("Electronics");
        product.CategoryId.Should().Be(10);
    }

    /// <summary>
    /// TEST SENARYOSU 9: Kategori içinde birden fazla ürün olu?turma
    /// </summary>
    [Fact]
    public void Category_WithMultipleProducts_ShouldContainAllProducts()
    {
        // Arrange & Act
        var product1 = ProductBuilder.NewProduct()
            .WithId(1)
            .WithName("Product 1")
            .Build();

        var product2 = ProductBuilder.NewProduct()
            .WithId(2)
            .WithName("Product 2")
            .Build();

        var category = CategoryBuilder.NewCategory()
            .WithName("Test Category")
            .AddProduct(product1)
            .AddProduct(product2)
            .Build();

        // Assert
        category.Products.Should().HaveCount(2);
        category.Products.Should().Contain(p => p.Name == "Product 1");
        category.Products.Should().Contain(p => p.Name == "Product 2");
    }

    #endregion

    #region Çoklu Nesne Olu?turma

    /// <summary>
    /// TEST SENARYOSU 10: BuildList ile birden fazla ürün olu?turma
    /// Test için çok say?da nesne gerekti?inde kullan??l?
    /// </summary>
    [Fact]
    public void Products_BuildList_ShouldCreateMultipleProducts()
    {
        // Arrange & Act
        var products = ProductBuilder.NewProduct()
            .WithName("Bulk Product")
            .BuildList(5);

        // Assert
        products.Should().HaveCount(5);
        products.Should().AllSatisfy(p => p.Name.Should().Contain("Bulk Product"));
        
        // Her ürünün ID'si farkl? olmal?
        products.Select(p => p.Id).Should().OnlyHaveUniqueItems();
    }

    /// <summary>
    /// TEST SENARYOSU 11: Farkl? özelliklerle birden fazla ürün olu?turma
    /// </summary>
    [Fact]
    public void Products_WithVariousProperties_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Farkl? senaryolar için ürünler
        var products = new List<Product>
        {
            ProductBuilder.NewProduct().WithName("Normal Product").Build(),
            ProductBuilder.NewProduct().WithName("Expensive Product").Expensive().Build(),
            ProductBuilder.NewProduct().WithName("Out of Stock Product").OutOfStock().Build(),
            ProductBuilder.NewProduct().WithName("Low Stock Product").LowStock().Build()
        };

        // Assert
        products.Should().HaveCount(4);
        products[0].Stock.Should().Be(10); // Normal
        products[1].Price.Should().BeGreaterThan(1000m); // Expensive
        products[2].Stock.Should().Be(0); // Out of stock
        products[3].Stock.Should().BeLessThan(10); // Low stock
    }

    #endregion

    #region Kar??la?t?rma: Builder Kullanmadan vs Builder ile

    /// <summary>
    /// TEST SENARYOSU 12: Builder KULLANMADAN ürün olu?turma
    /// Dezavantajlar:
    /// - Çok fazla kod
    /// - Tüm alanlar? manuel doldurmak gerekiyor
    /// - Okunabilirlik dü?ük
    /// - Tekrar eden kod
    /// </summary>
    [Fact]
    public void Product_WithoutBuilder_RequiresMoreCode()
    {
        // Arrange & Act - Builder kullanmadan
        var product = new Product
        {
            Id = 1,
            Name = "Manual Product",
            Stock = 10,
            Price = 100.00m,
            CategoryId = 1,
            Category = null,
            ProductFeature = null,
            CreatedDate = DateTime.Now,
            UpdatedDate = null
        };

        // Assert
        product.Should().NotBeNull();
        product.Name.Should().Be("Manual Product");
    }

    /// <summary>
    /// TEST SENARYOSU 13: Builder ILE ürün olu?turma
    /// Avantajlar:
    /// - Temiz ve okunabilir kod
    /// - Sadece önemli alanlar? belirtmek yeterli
    /// - Varsay?lan de?erler otomatik
    /// - Fluent interface ile ak?c? kod
    /// </summary>
    [Fact]
    public void Product_WithBuilder_IsCleaner()
    {
        // Arrange & Act - Builder ile
        var product = ProductBuilder.NewProduct()
            .WithName("Builder Product")
            .Build();

        // Assert
        product.Should().NotBeNull();
        product.Name.Should().Be("Builder Product");
        // Di?er alanlar varsay?lan de?erlerle otomatik dolu
        product.Stock.Should().Be(10);
        product.Price.Should().Be(100.00m);
    }

    #endregion

    #region Gerçek Dünya Senaryolar?

    /// <summary>
    /// TEST SENARYOSU 14: E-ticaret sepet senaryosu
    /// Gerçek bir business case - sepete eklenen ürünleri test etme
    /// </summary>
    [Fact]
    public void ShoppingCart_AddProducts_ShouldCalculateTotalCorrectly()
    {
        // Arrange - Builder ile sepet ürünleri olu?tur
        var laptop = ProductBuilder.NewProduct()
            .WithName("Laptop")
            .WithPrice(15000m)
            .Build();

        var mouse = ProductBuilder.NewProduct()
            .WithName("Mouse")
            .WithPrice(250m)
            .Build();

        var keyboard = ProductBuilder.NewProduct()
            .WithName("Keyboard")
            .WithPrice(750m)
            .Build();

        // Act
        var cartItems = new List<Product> { laptop, mouse, keyboard };
        var total = cartItems.Sum(p => p.Price);

        // Assert
        total.Should().Be(16000m);
        cartItems.Should().HaveCount(3);
    }

    /// <summary>
    /// TEST SENARYOSU 15: Stok kontrolü senaryosu
    /// ?? kural?: Stok 5'in alt?ndaysa uyar? verilmeli
    /// </summary>
    [Theory]
    [InlineData(0, true)]  // Stokta yok - uyar? olmal?
    [InlineData(3, true)]  // Dü?ük stok - uyar? olmal?
    [InlineData(5, false)] // Normal stok - uyar? olmamal?
    [InlineData(10, false)] // Yüksek stok - uyar? olmamal?
    public void Product_StockControl_ShouldShowWarningWhenLow(int stock, bool shouldWarn)
    {
        // Arrange
        var product = ProductBuilder.NewProduct()
            .WithStock(stock)
            .Build();

        // Act - ?? kural? implementasyonu
        bool isLowStock = product.Stock < 5;

        // Assert
        isLowStock.Should().Be(shouldWarn);
    }

    /// <summary>
    /// TEST SENARYOSU 16: Fiyat indirimi hesaplama
    /// %20 indirim uyguland???nda do?ru hesaplama yap?lmal?
    /// </summary>
    [Fact]
    public void Product_ApplyDiscount_ShouldCalculateCorrectly()
    {
        // Arrange
        var product = ProductBuilder.NewProduct()
            .WithName("Discounted Product")
            .WithPrice(1000m)
            .Build();

        // Act - %20 indirim
        decimal discountPercentage = 20m;
        decimal discountedPrice = product.Price * (1 - discountPercentage / 100);

        // Assert
        discountedPrice.Should().Be(800m);
    }

    /// <summary>
    /// TEST SENARYOSU 17: Tarih kontrolü
    /// Olu?turulma tarihi güncellenme tarihinden önce olmal?
    /// </summary>
    [Fact]
    public void Product_DateValidation_CreatedDateShouldBeBeforeUpdatedDate()
    {
        // Arrange
        var createdDate = DateTime.Now.AddDays(-10);
        var updatedDate = DateTime.Now;

        var product = ProductBuilder.NewProduct()
            .WithCreatedDate(createdDate)
            .WithUpdatedDate(updatedDate)
            .Build();

        // Assert
        product.CreatedDate.Should().BeBefore(product.UpdatedDate.Value);
    }

    #endregion
}
