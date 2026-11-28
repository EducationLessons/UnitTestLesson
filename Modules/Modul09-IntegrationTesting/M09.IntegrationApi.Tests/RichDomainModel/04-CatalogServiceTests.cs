using FluentAssertions;
using Moq;

namespace M09.IntegrationApi.Tests.RichDomainModel;

/// <summary>
/// RICH DOMAIN MODEL — servisin unit testi
/// Test edilen kod: aynı klasördeki 02-CatalogService.cs
///
/// Kurallar domain'de test edildi (03 numaralı dosya). Serviste geriye kalan
/// tek sorumluluk ORKESTRASYON: yükle → ekle → kaydet.
/// Bu yüzden burada yalnızca iki test var; kuralları tekrar test etmiyoruz.
///
/// Mock hâlâ var, ama rolü değişti: artık "ISBN kayıtlı mı?" sorusunu CEVAPLAMIYOR,
/// yalnızca kataloğu veriyor ve kaydedilip kaydedilmediğini gözlüyor.
/// </summary>
public class CatalogServiceTests
{
    [Fact]
    public async Task AddBookAsync_WithNewIsbn_SavesTheCatalogWithTheBook()
    {
        var catalog = new BookCatalog();
        var repository = new Mock<IBookCatalogRepository>();
        repository.Setup(r => r.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        var service = new CatalogService(repository.Object);

        var book = await service.AddBookAsync("978-975-000-001", "Kayıp Zaman", 189.90m);

        catalog.Books.Should().ContainSingle().Which.Should().BeSameAs(book);
        repository.Verify(r => r.SaveAsync(catalog, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddBookAsync_WithExistingIsbn_ThrowsWithoutSaving()
    {
        // Çakışmayı mock'a söyletmiyoruz: katalogda kitap GERÇEKTEN var.
        var catalog = new BookCatalog();
        catalog.Add(new Isbn("978-975-000-001"), "Var Olan", 100m);
        var repository = new Mock<IBookCatalogRepository>();
        repository.Setup(r => r.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        var service = new CatalogService(repository.Object);

        var act = () => service.AddBookAsync("978-975-000-001", "Yeni Kitap", 150m);

        await act.Should().ThrowAsync<DuplicateIsbnException>();
        repository.Verify(r => r.SaveAsync(It.IsAny<BookCatalog>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
