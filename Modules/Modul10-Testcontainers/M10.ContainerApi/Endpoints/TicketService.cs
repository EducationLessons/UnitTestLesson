using M10.ContainerApi.Caching;
using M10.ContainerApi.Data;
using M10.ContainerApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace M10.ContainerApi.Endpoints;

/// <summary>
/// Önbellek + veritabanını birlikte kullanan uygulama servisi.
///
/// Test etmek için İKİ GERÇEK ALTYAPI gerekir: PostgreSQL ve Redis.
/// Testcontainers ikisini de tek seferlik (disposable) olarak sağlar.
/// </summary>
public sealed class TicketService(TicketDbContext db, ITicketCache cache)
{
    /// <summary>Önbellek yaşam süresi.</summary>
    public static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    /// <summary>Önce önbelleğe, yoksa veritabanına bakar (cache-aside deseni).</summary>
    public async Task<Ticket?> GetByReferenceAsync(string reference, CancellationToken cancellationToken = default)
    {
        var cached = await cache.GetAsync(reference, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var ticket = await db.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Reference == reference, cancellationToken);

        if (ticket is not null)
        {
            await cache.SetAsync(ticket, CacheTtl, cancellationToken);
        }

        return ticket;
    }

    /// <summary>Yeni talep oluşturur.</summary>
    public async Task<Ticket> CreateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    /// <summary>
    /// Konuya göre arama.
    /// PostgreSQL'de LIKE büyük/küçük harf DUYARLIDIR; bu yüzden ILIKE karşılığı
    /// olan EF.Functions.ILike kullanıyoruz. Bu davranış yalnızca GERÇEK
    /// PostgreSQL ile doğrulanabilir.
    /// </summary>
    public Task<List<Ticket>> SearchAsync(string term, CancellationToken cancellationToken = default) =>
        db.Tickets
            .AsNoTracking()
            .Where(t => EF.Functions.ILike(t.Subject, $"%{term}%"))
            .OrderBy(t => t.Reference)
            .ToListAsync(cancellationToken);

    /// <summary>Belirli bir etikete sahip talepler (PostgreSQL dizi sorgusu).</summary>
    public Task<List<Ticket>> ByTagAsync(string tag, CancellationToken cancellationToken = default) =>
        db.Tickets
            .AsNoTracking()
            .Where(t => t.Tags.Contains(tag))
            .OrderBy(t => t.Reference)
            .ToListAsync(cancellationToken);
}
