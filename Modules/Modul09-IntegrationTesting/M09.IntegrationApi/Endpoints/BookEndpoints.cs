using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.External;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace M09.IntegrationApi.Endpoints;

/// <summary>Kitap oluşturma isteği.</summary>
public sealed record CreateBookRequest(string Isbn, string Title, string Author, decimal PriceTry, int PublishedYear);

/// <summary>Kitap yanıtı.</summary>
public sealed record BookResponse(int Id, string Isbn, string Title, string Author, decimal PriceTry, int PublishedYear);

/// <summary>Yabancı para cinsinden fiyat yanıtı.</summary>
public sealed record PriceInCurrencyResponse(int BookId, string Currency, decimal Price);

/// <summary>Uygulamanın HTTP uç noktaları.</summary>
public static class BookEndpoints
{
    public static void MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var books = app.MapGroup("/api/books");

        books.MapGet("/", ListAsync);
        books.MapGet("/{id:int}", GetAsync);
        books.MapPost("/", CreateAsync);
        books.MapGet("/search", SearchAsync);
        books.MapGet("/{id:int}/price/{currency}", PriceInCurrencyAsync);

        // Korumalı uç nokta: entegrasyon testinde test kimlik doğrulama
        // şeması ile erişeceğiz.
        books.MapDelete("/{id:int}", DeleteAsync).RequireAuthorization("AdminOnly");
    }

    private static async Task<Ok<IReadOnlyList<BookResponse>>> ListAsync(
        AppDbContext db, CancellationToken cancellationToken)
    {
        var books = await db.Books
            .AsNoTracking()
            .OrderBy(b => b.Title)
            .Select(b => new BookResponse(b.Id, b.Isbn, b.Title, b.Author, b.PriceTry, b.PublishedYear))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok<IReadOnlyList<BookResponse>>(books);
    }

    private static async Task<Results<Ok<BookResponse>, NotFound>> GetAsync(
        int id, AppDbContext db, CancellationToken cancellationToken)
    {
        var book = await db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        return book is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(new BookResponse(
                book.Id, book.Isbn, book.Title, book.Author, book.PriceTry, book.PublishedYear));
    }

    private static async Task<Results<Created<BookResponse>, Conflict<string>, ValidationProblem>> CreateAsync(
        CreateBookRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Isbn))
        {
            errors[nameof(request.Isbn)] = ["ISBN zorunludur."];
        }

        if (request.PriceTry <= 0)
        {
            errors[nameof(request.PriceTry)] = ["Fiyat pozitif olmalıdır."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        // ÇAKIŞMA kontrolü: benzersiz ISBN kısıtı veritabanında da var,
        // ama kullanıcıya 409 dönebilmek için burada da bakıyoruz.
        if (await db.Books.AnyAsync(b => b.Isbn == request.Isbn, cancellationToken))
        {
            return TypedResults.Conflict($"'{request.Isbn}' ISBN'li kitap zaten kayıtlı.");
        }

        var book = new Book
        {
            Isbn = request.Isbn,
            Title = request.Title,
            Author = request.Author,
            PriceTry = request.PriceTry,
            PublishedYear = request.PublishedYear,
        };

        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created(
            $"/api/books/{book.Id}",
            new BookResponse(book.Id, book.Isbn, book.Title, book.Author, book.PriceTry, book.PublishedYear));
    }

    /// <summary>
    /// Arama: SAĞLAYICIYA BAĞLI davranışın en güzel örneği.
    /// SQLite'ta LIKE varsayılan olarak ASCII için büyük/küçük harf duyarsızdır;
    /// PostgreSQL'de LIKE duyarlıdır. Bu yüzden bu davranış GERÇEK sağlayıcıyla
    /// test edilmelidir — EF InMemory bunu asla yakalayamaz.
    /// </summary>
    private static async Task<Ok<IReadOnlyList<BookResponse>>> SearchAsync(
        string term, AppDbContext db, CancellationToken cancellationToken)
    {
        var books = await db.Books
            .AsNoTracking()
            .Where(b => EF.Functions.Like(b.Title, $"%{term}%"))
            .OrderBy(b => b.Title)
            .Select(b => new BookResponse(b.Id, b.Isbn, b.Title, b.Author, b.PriceTry, b.PublishedYear))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok<IReadOnlyList<BookResponse>>(books);
    }

    private static async Task<Results<Ok<PriceInCurrencyResponse>, NotFound, ProblemHttpResult>> PriceInCurrencyAsync(
        int id,
        string currency,
        AppDbContext db,
        ICurrencyClient currencyClient,
        CancellationToken cancellationToken)
    {
        var book = await db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book is null)
        {
            return TypedResults.NotFound();
        }

        try
        {
            var rate = await currencyClient.GetTryRateAsync(currency, cancellationToken);

            return TypedResults.Ok(new PriceInCurrencyResponse(
                book.Id, currency.ToUpperInvariant(), decimal.Round(book.PriceTry / rate, 2)));
        }
        catch (KeyNotFoundException)
        {
            return TypedResults.Problem($"'{currency}' para birimi desteklenmiyor.", statusCode: 400);
        }
        catch (HttpRequestException)
        {
            // Dış servis çöktüğünde 502 dönmek bir SÖZLEŞMEDİR ve test edilmelidir.
            return TypedResults.Problem("Kur servisine ulaşılamıyor.", statusCode: 502);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient zaman aşımı HttpRequestException DEĞİL, TaskCanceledException fırlatır.
            // İstemci isteği iptal etmediyse bu bir dış servis hatasıdır → yine 502.
            return TypedResults.Problem("Kur servisi zamanında yanıt vermedi.", statusCode: 502);
        }
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(
        int id, AppDbContext db, CancellationToken cancellationToken)
    {
        var deleted = await db.Books.Where(b => b.Id == id).ExecuteDeleteAsync(cancellationToken);

        return deleted > 0 ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}
