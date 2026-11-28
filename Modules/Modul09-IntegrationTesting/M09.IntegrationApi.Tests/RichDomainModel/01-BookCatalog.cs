namespace M09.IntegrationApi.Tests.RichDomainModel;

// =====================================================================================
// RICH DOMAIN MODEL örneği — "Bu kural serviste durmak zorunda mıydı?"
//
// Mevcut BookService (Services/07-BookService.cs) ANEMİK modelle çalışır:
// Book yalnızca veri taşır, kurallar serviste durur:
//
//     if (string.IsNullOrWhiteSpace(request.Isbn)) ...            → doğrulama serviste
//     if (request.PriceTry <= 0) ...                              → doğrulama serviste
//     if (await repository.ExistsByIsbnAsync(request.Isbn)) ...   → çakışma kontrolü serviste
//
// Bu yüzden o kuralları test etmek için servisi kurmak, repository'yi MOCK'lamak,
// cache ve logger geçmek gerekti (09-BookServiceUnitTests.cs).
//
// Rich domain modelde kurallar VERİNİN YANINDA durur:
//   • "ISBN boş olamaz"            → Isbn değer nesnesi
//   • "Fiyat pozitif olmalı"       → CatalogBook
//   • "Aynı ISBN iki kez eklenemez"→ BookCatalog (kitapların sahibi olan aggregate)
//
// Sonuç: kurallar mock'suz, saf unit testle test edilir (03 numaralı dosya)
// ve servis birkaç satırlık bir orkestrasyona iner (02 numaralı dosya).
//
// DÜRÜST SINIR: BookCatalog benzersizliği garanti edebilmek için kitapların HEPSİNİ
// bellekte tutar. Küçük bir küme için (bir yayınevinin kataloğu, bir sepetin satırları)
// doğru tasarımdır. Milyonlarca satırlık bir tabloda aggregate'i yüklemek mümkün değildir;
// orada benzersizliğin son garantisi yine veritabanındaki benzersiz indekstir
// (bkz. 10-BookServiceIntegrationTests.cs, Repository_AddingSeededIsbnAgain_...).
// =====================================================================================

/// <summary>
/// DEĞER NESNESİ: geçersiz bir ISBN hiç OLUŞAMAZ.
/// Bir Isbn örneğiniz varsa geçerlidir; kimsenin tekrar kontrol etmesi gerekmez.
/// </summary>
public sealed record Isbn
{
    public string Value { get; }

    public Isbn(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("ISBN zorunludur.", nameof(value));
        }

        // "978-1 " ile "978-1" aynı ISBN'dir: karşılaştırma kuralı da burada.
        Value = value.Trim();
    }
}

/// <summary>Katalogdaki kitap. Yalnızca BookCatalog üzerinden oluşturulur.</summary>
public sealed class CatalogBook
{
    public Isbn Isbn { get; }

    public string Title { get; }

    public decimal PriceTry { get; }

    internal CatalogBook(Isbn isbn, string title, decimal priceTry)
    {
        if (priceTry <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceTry), "Fiyat pozitif olmalıdır.");
        }

        Isbn = isbn;
        Title = title;
        PriceTry = priceTry;
    }
}

/// <summary>Aynı ISBN ikinci kez eklenmek istendiğinde fırlatılan DOMAIN hatası.</summary>
public sealed class DuplicateIsbnException(Isbn isbn)
    : Exception($"'{isbn.Value}' ISBN'li kitap zaten kayıtlı.");

/// <summary>
/// AGGREGATE: kitapların sahibi. Kitap eklemenin TEK yolu Add metodudur,
/// bu yüzden "aynı ISBN iki kez eklenemez" kuralı atlanamaz.
/// </summary>
public sealed class BookCatalog
{
    private readonly List<CatalogBook> _books = [];

    public IReadOnlyList<CatalogBook> Books => _books;

    public CatalogBook Add(Isbn isbn, string title, decimal priceTry)
    {
        // Serviste duran çakışma kontrolünün yeni yeri.
        if (_books.Any(book => book.Isbn == isbn))
        {
            throw new DuplicateIsbnException(isbn);
        }

        var book = new CatalogBook(isbn, title, priceTry);
        _books.Add(book);

        return book;
    }
}
