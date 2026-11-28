using M09.IntegrationApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace M09.IntegrationApi.Endpoints;

/// <summary>
/// Uygulamanın HTTP uç noktaları.
///
/// Endpoint'ler İNCE tutulur: iş mantığı yok, veritabanı yok.
/// Tek işleri servisi çağırmak ve sonucu HTTP durum koduna çevirmektir.
/// İş kuralları → Services/07-BookService.cs
/// </summary>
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
        IBookService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.ListAsync(cancellationToken));

    private static async Task<Results<Ok<BookResponse>, NotFound>> GetAsync(
        int id, IBookService service, CancellationToken cancellationToken)
    {
        var book = await service.GetByIdAsync(id, cancellationToken);

        return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
    }

    private static async Task<Results<Created<BookResponse>, Conflict<string>, ValidationProblem>> CreateAsync(
        CreateBookRequest request, IBookService service, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);

        return result.Status switch
        {
            CreateBookStatus.Invalid => TypedResults.ValidationProblem(result.Errors!),
            CreateBookStatus.DuplicateIsbn => TypedResults.Conflict($"'{request.Isbn}' ISBN'li kitap zaten kayıtlı."),
            _ => TypedResults.Created($"/api/books/{result.Book!.Id}", result.Book),
        };
    }

    private static async Task<Ok<IReadOnlyList<BookResponse>>> SearchAsync(
        string term, IBookService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.SearchAsync(term, cancellationToken));

    private static async Task<Results<Ok<PriceInCurrencyResponse>, NotFound, ProblemHttpResult>> PriceInCurrencyAsync(
        int id,
        string currency,
        IBookPriceService service,
        CancellationToken cancellationToken)
    {
        // Hesaplama serviste; burada yalnızca dış servis hatalarını HTTP SÖZLEŞMESİNE çeviriyoruz.
        try
        {
            var price = await service.GetPriceAsync(id, currency, cancellationToken);

            return price is null ? TypedResults.NotFound() : TypedResults.Ok(price);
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
        int id, IBookService service, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound();
}
