namespace M09.IntegrationApi.Services;

/// <summary>Kitap oluşturma isteği.</summary>
public sealed record CreateBookRequest(string Isbn, string Title, string Author, decimal PriceTry, int PublishedYear);

/// <summary>Kitap yanıtı.</summary>
public sealed record BookResponse(int Id, string Isbn, string Title, string Author, decimal PriceTry, int PublishedYear);

/// <summary>Yabancı para cinsinden fiyat yanıtı.</summary>
public sealed record PriceInCurrencyResponse(int BookId, string Currency, decimal Price);

/// <summary>Kitap oluşturma işleminin olası sonuçları.</summary>
public enum CreateBookStatus
{
    Created,
    Invalid,
    DuplicateIsbn,
}

/// <summary>
/// Kitap oluşturma sonucu. Servis HTTP bilmez (201/400/409 demez);
/// SONUCU söyler, durum koduna çevirmek endpoint'in işidir.
/// </summary>
public sealed record CreateBookResult(
    CreateBookStatus Status,
    BookResponse? Book = null,
    Dictionary<string, string[]>? Errors = null)
{
    public static CreateBookResult Created(BookResponse book) => new(CreateBookStatus.Created, Book: book);

    public static CreateBookResult Invalid(Dictionary<string, string[]> errors) =>
        new(CreateBookStatus.Invalid, Errors: errors);

    public static CreateBookResult DuplicateIsbn() => new(CreateBookStatus.DuplicateIsbn);
}
