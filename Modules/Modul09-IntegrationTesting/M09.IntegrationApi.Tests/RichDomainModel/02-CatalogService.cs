namespace M09.IntegrationApi.Tests.RichDomainModel;

/// <summary>Kataloğu yükleyen ve kaydeden sınır.</summary>
public interface IBookCatalogRepository
{
    Task<BookCatalog> GetAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(BookCatalog catalog, CancellationToken cancellationToken = default);
}

/// <summary>
/// Rich domain modelde servis İNCELİR: yükle → domain'e söyle → kaydet.
///
/// Dikkat: burada tek bir "if" yok.
///   • ISBN boş mu?          → new Isbn(...) karar verir
///   • Fiyat pozitif mi?     → CatalogBook karar verir
///   • ISBN zaten kayıtlı mı? → catalog.Add(...) karar verir
///
/// Mevcut BookService.CreateAsync ile karşılaştırın (Services/07-BookService.cs).
/// </summary>
public sealed class CatalogService(IBookCatalogRepository repository)
{
    public async Task<CatalogBook> AddBookAsync(
        string isbn, string title, decimal priceTry, CancellationToken cancellationToken = default)
    {
        var catalog = await repository.GetAsync(cancellationToken);

        var book = catalog.Add(new Isbn(isbn), title, priceTry);

        await repository.SaveAsync(catalog, cancellationToken);

        return book;
    }
}
