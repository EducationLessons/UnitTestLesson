using FluentAssertions;

namespace M09.IntegrationApi.Tests.RichDomainModel;

/// <summary>
/// RICH DOMAIN MODEL — kuralların unit testi
/// Test edilen kod: aynı klasördeki 01-BookCatalog.cs
///
/// 09-BookServiceUnitTests.cs ile karşılaştırın. Aynı kurallar test ediliyor, ama:
///   • Mock YOK        (repository'ye "true dön" demiyoruz)
///   • Cache YOK, logger YOK
///   • async/await YOK
///   • Kurulum tek satır: new BookCatalog()
///
/// Kural verinin yanında durduğu için testi de en ucuz seviyede yazılır.
/// </summary>
public class BookCatalogTests
{
    [Fact]
    public void Add_WithNewIsbn_AddsTheBook()
    {
        var catalog = new BookCatalog();

        var book = catalog.Add(new Isbn("978-975-000-001"), "Kayıp Zaman", 189.90m);

        catalog.Books.Should().ContainSingle().Which.Should().BeSameAs(book);
        book.Title.Should().Be("Kayıp Zaman");
    }

    [Fact]
    public void Add_WithExistingIsbn_ThrowsDuplicateIsbn()
    {
        // Serviste: mock.Setup(r => r.ExistsByIsbnAsync(...)).ReturnsAsync(true)
        // Burada:   kitabı gerçekten ekliyoruz. Cevabı biz uydurmuyoruz, domain veriyor.
        var catalog = new BookCatalog();
        catalog.Add(new Isbn("978-975-000-001"), "Var Olan", 100m);

        var act = () => catalog.Add(new Isbn("978-975-000-001"), "Yeni Kitap", 150m);

        act.Should().Throw<DuplicateIsbnException>().WithMessage("*978-975-000-001*");
        catalog.Books.Should().ContainSingle("reddedilen kitap kataloğa girmemeli");
    }

    [Fact]
    public void Add_WithSameIsbnPaddedWithSpaces_ThrowsDuplicateIsbn()
    {
        // "Aynı ISBN" ne demek? Bu tanım Isbn değer nesnesinde: boşluklar önemsiz.
        // Anemik modelde bu karşılaştırma her kullanan yerde ayrı ayrı hatırlanmak zorundaydı.
        var catalog = new BookCatalog();
        catalog.Add(new Isbn("978-975-000-001"), "Var Olan", 100m);

        var act = () => catalog.Add(new Isbn("  978-975-000-001  "), "Yeni Kitap", 150m);

        act.Should().Throw<DuplicateIsbnException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Isbn_WithEmptyValue_Throws(string value)
    {
        var act = () => new Isbn(value);

        act.Should().Throw<ArgumentException>().WithMessage("ISBN zorunludur.*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Add_WithNonPositivePrice_Throws(int priceTry)
    {
        var catalog = new BookCatalog();

        var act = () => catalog.Add(new Isbn("978-975-000-001"), "Başlık", priceTry);

        act.Should().Throw<ArgumentOutOfRangeException>();
        catalog.Books.Should().BeEmpty();
    }
}
