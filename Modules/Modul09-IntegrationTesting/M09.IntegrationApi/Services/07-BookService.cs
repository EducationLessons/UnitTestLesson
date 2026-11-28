using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Messaging;
using M09.IntegrationApi.Repositories;
using Microsoft.Extensions.Caching.Memory;

namespace M09.IntegrationApi.Services;

/// <summary>Kitaplarla ilgili iş kuralları.</summary>
public interface IBookService
{
    Task<IReadOnlyList<BookResponse>> ListAsync(CancellationToken cancellationToken = default);

    Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookResponse>> SearchAsync(string term, CancellationToken cancellationToken = default);

    Task<CreateBookResult> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// İŞ MANTIĞI burada durur; endpoint'ler yalnızca HTTP'ye çevirir.
///
/// Dört bağımlılık alır:
///   • IBookRepository → veriye erişim (yavaş ve dış kaynak: veritabanı)
///   • IMemoryCache    → tek kitap okumalarını önbelleğe alır
///   • ILogger         → olup biteni kaydeder
///   • IQueueService   → kitap eklenince olay yayınlar (dış kaynak: RabbitMQ)
///
/// Aynı sınıf iki seviyede test edilir:
///   • UNIT        → repository ve kuyruk SAHTE (mock). Kurallar test edilir: doğrulama, çakışma, cache, olay.
///   • INTEGRATION → repository ve kuyruk GERÇEK (PostgreSQL + RabbitMQ). Kurallar + sorgular + mesaj birlikte.
/// </summary>
public sealed class BookService(
    IBookRepository repository,
    IMemoryCache cache,
    ILogger<BookService> logger,
    IQueueService queue) : IBookService
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<BookResponse>> ListAsync(CancellationToken cancellationToken = default)
    {
        var books = await repository.ListAsync(cancellationToken);

        return books.Select(ToResponse).ToList();
    }

    public async Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey(id), out BookResponse? cached))
        {
            logger.LogDebug("Kitap {BookId} önbellekten okundu.", id);
            return cached;
        }

        var book = await repository.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            // Bulunamayan kitap önbelleğe ALINMAZ: az sonra eklenirse görünmez kalırdı.
            return null;
        }

        var response = ToResponse(book);
        cache.Set(CacheKey(id), response, CacheDuration);

        return response;
    }

    public async Task<IReadOnlyList<BookResponse>> SearchAsync(string term, CancellationToken cancellationToken = default)
    {
        var books = await repository.SearchByTitleAsync(term, cancellationToken);

        return books.Select(ToResponse).ToList();
    }

    public async Task<CreateBookResult> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Isbn))
        {
            errors[nameof(request.Isbn)] = new[] { "ISBN zorunludur." };
        }

        if (request.PriceTry <= 0)
        {
            errors[nameof(request.PriceTry)] = new[] { "Fiyat pozitif olmalıdır." };
        }

        if (errors.Count > 0)
        {
            return CreateBookResult.Invalid(errors);
        }

        // ÇAKIŞMA kontrolü: benzersiz ISBN kısıtı veritabanında da var,
        // ama kullanıcıya anlamlı bir sonuç dönebilmek için burada da bakıyoruz.
        if (await repository.ExistsByIsbnAsync(request.Isbn, cancellationToken))
        {
            logger.LogWarning("'{Isbn}' ISBN'li kitap zaten kayıtlı; ekleme reddedildi.", request.Isbn);
            return CreateBookResult.DuplicateIsbn();
        }

        var book = new Book
        {
            Isbn = request.Isbn,
            Title = request.Title,
            Author = request.Author,
            PriceTry = request.PriceTry,
            PublishedYear = request.PublishedYear,
        };

        await repository.AddAsync(book, cancellationToken);
        logger.LogInformation("Kitap {BookId} eklendi: {Title}.", book.Id, book.Title);

        // Kitap KAYDEDİLDİKTEN sonra olay yayınlanır; reddedilen istek olay üretmez.
        // Bilinen sınır: kayıt başarılı olup yayın başarısız olursa olay kaybolur.
        // Gerçek projede çözümü Outbox desenidir; bu dersin kapsamı dışında.
        await queue.PublishAsync(
            QueueNames.BookCreated,
            new BookCreatedEvent(book.Id, book.Isbn, book.Title, book.PriceTry),
            cancellationToken);

        return CreateBookResult.Created(ToResponse(book));
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);

        // Silinen kitap önbellekte kalmamalı; yoksa 5 dakika boyunca "var" görünür.
        cache.Remove(CacheKey(id));

        return deleted;
    }

    private static string CacheKey(int id) => $"book:{id}";

    private static BookResponse ToResponse(Book book) =>
        new(book.Id, book.Isbn, book.Title, book.Author, book.PriceTry, book.PublishedYear);
}
