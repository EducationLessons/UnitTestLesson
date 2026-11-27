using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 05 — "Temel Assert'ler sonucu ifade eder"
///
/// KURAL: hatayı en iyi AÇIKLAYAN, en DAR assert'i seç.
/// Assert.True(list.Count == 1) yerine Assert.Single(list) yazarsanız,
/// test kırıldığında xUnit size kaç eleman olduğunu da söyler.
/// </summary>
public class CoreAssertionTests
{
    [Fact]
    public void Equal_ComparesValues()
    {
        var product = new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5);
        product.IncreasePriceByPercent(20m);

        Assert.Equal(300m, product.Price);
        Assert.NotEqual(250m, product.Price);

        // decimal/double karşılaştırmalarında hassasiyet belirtilebilir:
        Assert.Equal(300.001m, product.Price, precision: 2);
    }

    [Fact]
    public void TrueFalse_ForBooleanContracts()
    {
        var product = new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5);

        Assert.True(product.Stock > 0, "Ürün stokta olmalıydı.");
        Assert.False(product.Stock == 0);
    }

    [Fact]
    public void NullNotNull_ForOptionalResults()
    {
        var catalog = new Catalog();
        catalog.Add(new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5));

        Assert.NotNull(catalog.Find("MOUSE-01"));
        Assert.Null(catalog.Find("YOK-01"));
    }

    [Fact]
    public void SameNotSame_CompareReferences()
    {
        var catalog = new Catalog();
        var product = new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5);
        catalog.Add(product);

        // Same: AYNI nesne mi? (referans eşitliği)
        Assert.Same(product, catalog.Find("MOUSE-01"));

        // NotSame: eşit değerli ama farklı nesneler.
        Assert.NotSame(product, new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5));
    }

    [Fact]
    public void ContainsDoesNotContain_ForCollections()
    {
        var catalog = new Catalog();
        var mouse = new Product("MOUSE-01", "Kablosuz Mouse", 250m, 5);
        catalog.Add(mouse);

        Assert.Contains(mouse, catalog.All);
        Assert.DoesNotContain(catalog.All, p => p.ProductCode == "YOK-01");
    }

    [Fact]
    public void EmptyNotEmptySingle_DescribeCollectionSize()
    {
        var catalog = new Catalog();
        Assert.Empty(catalog.InStock());

        catalog.Add(new Product("MOUSE-01", "Kablosuz Mouse", 250m, stock: 5));
        Assert.NotEmpty(catalog.InStock());

        // Single hem "tek eleman var" der hem de o elemanı döndürür.
        var only = Assert.Single(catalog.InStock());
        Assert.Equal("MOUSE-01", only.ProductCode);
    }

    [Fact]
    public void AllAndCollection_WhenEveryElementMatters()
    {
        var catalog = new Catalog();
        catalog.Add(new Product("A-1", "Ampul", 30m, 4));
        catalog.Add(new Product("B-1", "Bant", 15m, 9));
        catalog.Add(new Product("C-1", "Cetvel", 8m, 0)); // stokta yok

        // All: her eleman için aynı kuralı doğrula.
        Assert.All(catalog.InStock(), p => Assert.True(p.Stock > 0));

        // Collection: eleman SAYISI ve SIRASI da sözleşmenin parçasıysa kullan.
        // InStock() isme göre sıralı döndüğü için sıra anlamlıdır.
        Assert.Collection(
            catalog.InStock(),
            first => Assert.Equal("Ampul", first.Name),
            second => Assert.Equal("Bant", second.Name));
    }

    [Fact]
    public void Equivalent_ComparesObjectGraphsStructurally()
    {
        var actual = new { ProductCode = "A-1", Tags = new[] { "yeni", "indirimli" } };

        // Equivalent: aynı yapıya sahip mi? (referans değil, içerik karşılaştırması)
        Assert.Equivalent(new { ProductCode = "A-1", Tags = new[] { "yeni", "indirimli" } }, actual);
    }
}
