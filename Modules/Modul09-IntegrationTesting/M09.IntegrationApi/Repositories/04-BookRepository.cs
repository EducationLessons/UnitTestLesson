using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace M09.IntegrationApi.Repositories;

/// <summary>
/// Kitap verisine erişim sınırı.
///
/// BookService veritabanını bilmez, yalnızca bu arayüzü bilir. Böylece:
///   • UNIT testte arayüzün sahtesi (mock) verilir → iş kuralları veritabanısız test edilir,
///   • INTEGRATION testte GERÇEK BookRepository verilir → sorgular gerçek veritabanında çalışır.
/// </summary>
public interface IBookRepository
{
    Task<IReadOnlyList<Book>> ListAsync(CancellationToken cancellationToken = default);

    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByIsbnAsync(string isbn, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Book>> SearchByTitleAsync(string term, CancellationToken cancellationToken = default);

    Task AddAsync(Book book, CancellationToken cancellationToken = default);

    /// <summary>Kitap silindiyse true, böyle bir kitap yoksa false döner.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// GERÇEK repository: EF Core ile veritabanına gider.
///
/// Buradaki kodun doğruluğu yalnızca gerçek bir veritabanıyla kanıtlanabilir:
/// LINQ'in SQL'e çevrilmesi, sıralama, LIKE davranışı, benzersiz indeks.
/// Bu yüzden bu sınıf MOCK'LANARAK değil, integration testle test edilir.
/// </summary>
public sealed class BookRepository(AppDbContext db) : IBookRepository
{
    public async Task<IReadOnlyList<Book>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Books.AsNoTracking().OrderBy(b => b.Title).ToListAsync(cancellationToken);

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> ExistsByIsbnAsync(string isbn, CancellationToken cancellationToken = default) =>
        db.Books.AnyAsync(b => b.Isbn == isbn, cancellationToken);

    /// <summary>
    /// SAĞLAYICIYA BAĞLI davranışın en güzel örneği.
    /// SQLite'ta LIKE varsayılan olarak ASCII için büyük/küçük harf duyarsızdır;
    /// PostgreSQL'de LIKE duyarlıdır. Bu yüzden bu davranış GERÇEK sağlayıcıyla
    /// test edilmelidir — mock ya da EF InMemory bunu asla yakalayamaz.
    /// </summary>
    public async Task<IReadOnlyList<Book>> SearchByTitleAsync(string term, CancellationToken cancellationToken = default) =>
        await db.Books
            .AsNoTracking()
            .Where(b => EF.Functions.Like(b.Title, $"%{term}%"))
            .OrderBy(b => b.Title)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Book book, CancellationToken cancellationToken = default)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await db.Books.Where(b => b.Id == id).ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }
}
