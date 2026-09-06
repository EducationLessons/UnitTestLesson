using FluentAssertions;
using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 05–06 — "EF Core test altyapısını DÜRÜSTÇE seç" ve
///              "Gerçek DbContext sorgu davranışını test et"
///
/// Üç seçenek, üç farklı gerçeklik seviyesi:
///
///   1) EF InMemory        : hızlı, AMA İLİŞKİSEL DEĞİL.
///                           Benzersiz indeks, foreign key, transaction ve
///                           SQL çevirisi davranışlarını YAKALAMAZ.
///                           Microsoft bunu veritabanı davranışı testi için ÖNERMEZ.
///   2) SQLite in-memory   : ilişkisel semantik var, hızlı.
///                           Ama sağlayıcı farkları vardır (tip sistemi, LIKE, tarih fonksiyonları).
///   3) Üretim veritabanı  : en yüksek sadakat. Testcontainers ile (Modül 10).
///
/// Aşağıdaki testler bu farkı SOMUT olarak gösteriyor.
/// </summary>
public class EfCoreProviderTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"test-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    private static (AppDbContext Db, SqliteConnection Connection) CreateSqliteContext()
    {
        // Bağlantıyı AÇIK tutmak zorundayız: kapanırsa bellek içi veritabanı silinir.
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        return (db, connection);
    }

    private static Book NewBook(string isbn, string title = "Örnek Kitap") => new()
    {
        Isbn = isbn, Title = title, Author = "Yazar", PriceTry = 100m, PublishedYear = 2024,
    };

    [Fact]
    public async Task InMemoryProvider_SilentlyIgnoresUniqueIndex()
    {
        // ❌ TEHLİKE: InMemory sağlayıcı benzersiz indeksi UYGULAMAZ.
        // Bu testi geçen kod, üretimde çakışma hatası alır.
        await using var db = CreateInMemoryContext();

        db.Books.Add(NewBook("978-AYNI"));
        db.Books.Add(NewBook("978-AYNI"));

        var act = async () => await db.SaveChangesAsync();

        await act.Should().NotThrowAsync(
            "EF InMemory ilişkisel kısıtları zorunlu kılmaz — bu yüzden yanıltıcıdır");

        db.Books.Should().HaveCount(2);
    }

    [Fact]
    public async Task SqliteProvider_EnforcesUniqueIndex()
    {
        // ✅ SQLite ilişkiseldir: aynı kısıt GERÇEKTEN uygulanır.
        var (db, connection) = CreateSqliteContext();
        await using var _ = db;
        await using var __ = connection;

        db.Books.Add(NewBook("978-AYNI"));
        db.Books.Add(NewBook("978-AYNI"));

        var act = async () => await db.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task SqliteProvider_EnforcesMaxLength()
    {
        // İlişkisel şemadan gelen bir başka kısıt.
        var (db, connection) = CreateSqliteContext();
        await using var _ = db;
        await using var __ = connection;

        // SQLite varsayılan olarak uzunluk kısıtını uygulamaz; bunu bilmek de
        // "sağlayıcı farklarını tanımak" dersinin parçasıdır.
        // Bu yüzden gerçekten kritik kısıtlar üretim veritabanıyla test edilmelidir (Modül 10).
        db.Books.Add(NewBook("978-COK-COK-UZUN-BIR-ISBN-DEGERI"));

        var act = async () => await db.SaveChangesAsync();

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SqliteProvider_ExecutesRealQueryTranslation()
    {
        // KONU 06: gerçek SORGU YOLUNU çalıştırıyoruz.
        // LINQ → SQL çevirisi başarısız olursa test burada kırılır;
        // InMemory'de ise LINQ bellekte çalıştığı için hata HİÇ görünmez.
        var (db, connection) = CreateSqliteContext();
        await using var _ = db;
        await using var __ = connection;

        db.Books.AddRange(
            NewBook("978-1", "Ada'nın Günlüğü"),
            NewBook("978-2", "Kayıp Zaman"),
            NewBook("978-3", "Zamanın Kısa Tarihi"));
        await db.SaveChangesAsync();

        var results = await db.Books
            .Where(b => EF.Functions.Like(b.Title, "%zaman%"))
            .OrderBy(b => b.Title)
            .Select(b => b.Title)
            .ToListAsync();

        // SQLite'ta LIKE, ASCII karakterler için büyük/küçük harf DUYARSIZDIR.
        // PostgreSQL'de aynı sorgu duyarlı olurdu → bu, sağlayıcıya bağlı bir davranıştır
        // ve tam sadakat için üretim veritabanı gerekir (Modül 10).
        results.Should().Contain("Kayıp Zaman");
    }

    [Fact]
    public async Task SqliteProvider_SupportsTransactionsAndRollback()
    {
        // Transaction davranışı ilişkisel bir gerçekliktir; InMemory'de yoktur.
        var (db, connection) = CreateSqliteContext();
        await using var _ = db;
        await using var __ = connection;

        db.Books.Add(NewBook("978-KALICI"));
        await db.SaveChangesAsync();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.Books.Add(NewBook("978-GERI-ALINACAK"));
            await db.SaveChangesAsync();

            await transaction.RollbackAsync();
        }

        // Değişiklik izleyicisini temizleyip veritabanının GERÇEK durumunu okuyoruz.
        db.ChangeTracker.Clear();

        var isbns = await db.Books.Select(b => b.Isbn).ToListAsync();
        isbns.Should().ContainSingle().Which.Should().Be("978-KALICI");
    }

    [Fact]
    public async Task AsNoTracking_DoesNotAttachEntitiesToTheChangeTracker()
    {
        // Değişiklik izleme davranışı da EF'in GERÇEK bir davranışıdır.
        var (db, connection) = CreateSqliteContext();
        await using var _ = db;
        await using var __ = connection;

        db.Books.Add(NewBook("978-TAKIP"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var untracked = await db.Books.AsNoTracking().ToListAsync();
        untracked.Should().ContainSingle();
        db.ChangeTracker.Entries().Should().BeEmpty();

        var tracked = await db.Books.ToListAsync();
        tracked.Should().ContainSingle();
        db.ChangeTracker.Entries().Should().ContainSingle();
    }
}
