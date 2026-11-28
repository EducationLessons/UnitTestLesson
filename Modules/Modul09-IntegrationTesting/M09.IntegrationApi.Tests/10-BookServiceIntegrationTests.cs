using System.Text.Json;
using FluentAssertions;
using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Messaging;
using M09.IntegrationApi.Repositories;
using M09.IntegrationApi.Services;
using M09.IntegrationApi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace M09.IntegrationApi.Tests;

/// <summary>
/// KONU 02 — "Unit–integration sınırını tanımla": BookService'in INTEGRATION testi
/// Test edilen kod: Services/07-BookService.cs + Repositories/04-BookRepository.cs
///
/// Unit testle (09 numaralı dosya) fark: repository ve kuyruk artık SAHTE değil.
///
///   • IBookRepository → GERÇEK BookRepository → GERÇEK AppDbContext → GERÇEK PostgreSQL
///   • IQueueService   → GERÇEK RabbitMqQueueService → GERÇEK RabbitMQ
///   • IMemoryCache    → gerçek MemoryCache (unit testteki ile aynı)
///   • ILogger         → NullLogger (unit testteki ile aynı)
///
/// Geçilen gerçek sınırlar: VERİTABANI ve MESAJ BROKER'I (ikisi de Docker'da).
/// HTTP yok, host yok, WebApplicationFactory yok; riski açığa çıkaran EN KÜÇÜK sınırı seçtik.
///
/// Bu testlerin kanıtladığı ve mock'lu unit testin ASLA kanıtlayamayacağı şeyler:
/// LINQ'in SQL'e çevrilmesi, sıralama, LIKE davranışı, benzersiz indeks, sütun uzunluğu,
/// fiyatın veritabanına gidip bozulmadan dönmesi, olayın gerçekten kuyruğa yazılması.
///
/// DOCKER GEREKİR. Docker'sız çalıştırmak için: dotnet test --filter "Kapsam!=Docker"
/// </summary>
[Trait("Kapsam", "Docker")]
[Collection(DockerCollection.Name)]
public sealed class BookServiceIntegrationTests(PostgresFixture postgres, RabbitMqFixture rabbitMq) : IAsyncLifetime
{
    private AppDbContext _db = null!;
    private BookRepository _repository = null!;
    private RabbitMqQueueService _queue = null!;
    private BookService _service = null!;

    public async Task InitializeAsync()
    {
        // Container paylaşılıyor; her test TEMİZ tablolar + aynı 3 SEED kitapla başlar
        // (Ada, Kayıp Zaman, Zeytin Ağacı) → sıra bağımsızlığı.
        await postgres.ResetAsync();
        await postgres.SeedAsync();

        // Kuyruk da temiz başlar: önceki testin olayı bu teste sızmasın.
        await rabbitMq.PurgeAsync(QueueNames.BookCreated);

        // Program.cs'teki zincirin aynısı, elle kuruldu: Service → Repository → DbContext,
        // ve Service → RabbitMqQueueService → RabbitMQ.
        _db = postgres.CreateDbContext();
        _repository = new BookRepository(_db);
        _queue = new RabbitMqQueueService(rabbitMq.ConnectionString);
        _service = new BookService(
            _repository, new MemoryCache(new MemoryCacheOptions()), NullLogger<BookService>.Instance, _queue);
    }

    public async Task DisposeAsync()
    {
        await _queue.DisposeAsync();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task ListAsync_WithSeededBooks_ReturnsThemOrderedByTitle()
    {
        var books = await _service.ListAsync();

        // Arrange yok: veri seed'den geliyor.
        // Sıralamayı VERİTABANI yapıyor (ORDER BY). Mock'ta sırayı biz verirdik,
        // yani test kendi yazdığımız listeyi doğrulamış olurdu.
        books.Select(b => b.Title).Should().Equal("Ada", "Kayıp Zaman", "Zeytin Ağacı");
    }

    [Fact]
    public async Task GetByIdAsync_WithSeededBook_ReturnsItWithExactPrice()
    {
        var id = await _db.Books.Where(b => b.Isbn == SeedIsbns.KayipZaman).Select(b => b.Id).SingleAsync();

        var book = await _service.GetByIdAsync(id);

        book!.Title.Should().Be("Kayıp Zaman");
        book.PriceTry.Should().Be(189.90m, "fiyat veritabanına kuruş olarak gidip bozulmadan dönmeli");
    }

    [Fact]
    public async Task SearchAsync_WithSameCase_MatchesTitle()
    {
        var books = await _service.SearchAsync("Zaman");

        books.Should().ContainSingle().Which.Title.Should().Be("Kayıp Zaman");
    }

    [Fact]
    public async Task SearchAsync_WithDifferentCase_FindsNothingOnPostgres()
    {
        var books = await _service.SearchAsync("ZAMAN");

        // LIKE davranışı SAĞLAYICIYA bağlıdır: PostgreSQL'de harf DUYARLIDIR.
        // Aynı arama SQLite'ta kitabı BULUR (ASCII için harf duyarsız). Yani SQLite ile
        // test eden ekip "arama harf duyarsız" sanır, üretimde (PostgreSQL) kullanıcı bulamaz.
        // Harf duyarsız arama isteniyorsa repository'de EF.Functions.ILike kullanılmalı.
        books.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_WritesTheBookToTheRealDatabase()
    {
        var result = await _service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Deniz Feneri", "Yeni Yazar", 99.90m, 2025));

        result.Status.Should().Be(CreateBookStatus.Created);
        result.Book!.Id.Should().BeGreaterThan(0, "Id'yi veritabanı atadı");

        // Servisin kullandığı bağlamdan DEĞİL, yepyeni bir bağlamdan okuyoruz:
        // satır gerçekten veritabanına yazılmış mı?
        await using var verifyDb = postgres.CreateDbContext();
        var saved = await verifyDb.Books.SingleAsync(b => b.Isbn == "978-975-000-001");

        saved.Title.Should().Be("Deniz Feneri");
        (await verifyDb.Books.CountAsync()).Should().Be(4, "3 seed kitap + yeni eklenen");
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PublishesBookCreatedEventToRabbitMq()
    {
        var result = await _service.CreateAsync(
            new CreateBookRequest("978-975-000-001", "Deniz Feneri", "Yeni Yazar", 99.90m, 2025));

        // Unit testte "PublishAsync çağrıldı mı?" diye sormuştuk.
        // Burada mesajı GERÇEK kuyruktan, bağımsız bir tüketici olarak okuyoruz.
        var message = await rabbitMq.GetNextMessageAsync(QueueNames.BookCreated);

        message.Should().NotBeNull("kitap eklenince olay kuyruğa yazılmalı");
        var published = JsonSerializer.Deserialize<BookCreatedEvent>(
            message!.Body.Span, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        // Olaydaki Id, veritabanının GERÇEKTEN atadığı Id: iki gerçek sistem aynı kitaptan bahsediyor.
        published.Should().Be(new BookCreatedEvent(result.Book!.Id, "978-975-000-001", "Deniz Feneri", 99.90m));
    }

    [Fact]
    public async Task CreateAsync_WithSeededIsbn_PublishesNothingToRabbitMq()
    {
        await _service.CreateAsync(
            new CreateBookRequest(SeedIsbns.Ada, "Başka Kitap", "Başka Yazar", 150m, 2025));

        var message = await rabbitMq.GetNextMessageAsync(QueueNames.BookCreated);

        message.Should().BeNull("reddedilen istek için olay yayınlanmamalı");
    }

    [Fact]
    public async Task CreateAsync_WithSeededIsbn_ReturnsDuplicateAndAddsNothing()
    {
        var result = await _service.CreateAsync(
            new CreateBookRequest(SeedIsbns.Ada, "Başka Kitap", "Başka Yazar", 150m, 2025));

        // Unit testte "ExistsByIsbnAsync true dönsün" diye BİZ söylemiştik.
        // Burada cevabı gerçek sorgu veriyor: ISBN seed'de var.
        result.Status.Should().Be(CreateBookStatus.DuplicateIsbn);

        await using var verifyDb = postgres.CreateDbContext();
        (await verifyDb.Books.CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task Repository_AddingSeededIsbnAgain_IsRejectedByTheDatabase()
    {
        // Servisteki çakışma kontrolü atlanırsa ne olur? (Örn. iki istek aynı anda gelir,
        // ikisi de "yok" cevabını alır.) Son savunma hattı veritabanındaki BENZERSİZ İNDEKS.
        // Sahte repository'de indeks yoktur: bu davranışı yalnızca gerçek veritabanı gösterir.
        var act = () => _repository.AddAsync(
            new Book { Isbn = SeedIsbns.Ada, Title = "İkinci Ada", Author = "Yazar", PriceTry = 60m });

        // 23505 = PostgreSQL'in "unique_violation" hata kodu: reddeden gerçekten veritabanı.
        (await act.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task Repository_AddingIsbnLongerThanTheColumn_IsRejectedByTheDatabase()
    {
        // Book.Isbn en fazla 20 karakter (HasMaxLength(20) → varchar(20)).
        // BookService uzunluğu DOĞRULAMIYOR. SQLite bu sınırı uygulamaz (bkz. 05-EfCoreProviderTests),
        // yani SQLite ile yazılan test yeşil kalırdı; PostgreSQL reddeder.
        var act = () => _repository.AddAsync(
            new Book { Isbn = new string('9', 21), Title = "Uzun ISBN", Author = "Yazar", PriceTry = 50m });

        // 22001 = "string_data_right_truncation".
        (await act.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.StringDataRightTruncation);
    }

    [Fact]
    public async Task GetByIdAsync_SecondRead_ComesFromCacheNotFromTheDatabase()
    {
        var id = await _db.Books.Where(b => b.Isbn == SeedIsbns.Ada).Select(b => b.Id).SingleAsync();

        var first = await _service.GetByIdAsync(id);

        // Satırı servisi ATLAYARAK, doğrudan veritabanında değiştiriyoruz.
        await using (var otherDb = postgres.CreateDbContext())
        {
            await otherDb.Books.Where(b => b.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Title, "Yeni Başlık"));
        }

        var second = await _service.GetByIdAsync(id);

        // Önbelleğin GERÇEK bedeli: veritabanı değişti ama servis 5 dakika eski değeri verir.
        first!.Title.Should().Be("Ada");
        second!.Title.Should().Be("Ada");
    }

    [Fact]
    public async Task DeleteAsync_AfterBookWasCached_RemovesTheRowAndTheCachedCopy()
    {
        var id = await _db.Books.Where(b => b.Isbn == SeedIsbns.ZeytinAgaci).Select(b => b.Id).SingleAsync();
        await _service.GetByIdAsync(id); // önbelleğe alındı

        var deleted = await _service.DeleteAsync(id);

        deleted.Should().BeTrue();
        (await _service.GetByIdAsync(id)).Should().BeNull("silinen kitap önbellekten de atılmalı");

        await using var verifyDb = postgres.CreateDbContext();
        (await verifyDb.Books.Select(b => b.Title).ToListAsync())
            .Should().BeEquivalentTo("Ada", "Kayıp Zaman");
    }
}
