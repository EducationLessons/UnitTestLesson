using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace M09.IntegrationApi.Tests.Infrastructure;

/// <summary>
/// BookService integration testleri için tek kullanımlık GERÇEK PostgreSQL.
///
/// Testcontainers, Docker'da bir PostgreSQL container'ı başlatır; testler bitince siler.
/// Container koleksiyon (DockerCollection) başına BİR KEZ başlar (pahalı: birkaç saniye); testler arası izolasyonu
/// ResetAsync sağlar (ucuz: iki DELETE).
///
/// İmaj etiketi AÇIKÇA sabitlenir ("postgres:17-alpine"): "latest" kullanmak,
/// testlerin bir gün sizden habersiz kırılması demektir.
///
/// Testcontainers'ın ayrıntıları (yaşam döngüsü, migration, sıfırlama) → Modül 10.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("books")
        .WithUsername("tester")
        .WithPassword("tester-parolasi")
        .WithCleanUp(true)
        .Build();

    public DbContextOptions<AppDbContext> Options { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // StartAsync, container HAZIR olana kadar bekler; sabit gecikme yok.
        await _postgres.StartAsync();

        // Üretim kodundaki AppDbContext'in AYNISI; değişen tek şey sağlayıcı: UseNpgsql.
        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var db = CreateDbContext();
        await db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    public AppDbContext CreateDbContext() => new(Options);

    /// <summary>Her testin BAŞINDA veriyi temizler — testler arası izolasyon.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Reservations.ExecuteDeleteAsync();
        await db.Books.ExecuteDeleteAsync();
    }

    /// <summary>
    /// SEED DATA: her testin başında veritabanında bulunan, BİLİNEN 3 kitap.
    ///
    /// Neden seed?
    ///   • Okuma testleri (listele, ara, getir) önce veri eklemek zorunda kalmaz.
    ///   • Veri servis üzerinden DEĞİL, doğrudan DbContext ile eklenir: Arrange adımı
    ///     test edilen koda (BookService.CreateAsync) bağımlı olmaz. CreateAsync bozulursa
    ///     yalnızca onun testleri kırılır, hepsi birden değil.
    ///
    /// Kural: seed KÜÇÜK ve SABİT kalır. Her test ResetAsync + SeedAsync ile aynı
    /// 3 kitapla başlar; bir testin eklediği ya da sildiği kitap diğerine sızmaz.
    /// </summary>
    public async Task SeedAsync()
    {
        await using var db = CreateDbContext();
        db.Books.AddRange(
            new Book { Isbn = SeedIsbns.Ada, Title = "Ada", Author = "Deniz Kaya", PriceTry = 120m, PublishedYear = 2019 },
            new Book { Isbn = SeedIsbns.KayipZaman, Title = "Kayıp Zaman", Author = "Ada Yazar", PriceTry = 189.90m, PublishedYear = 2024 },
            new Book { Isbn = SeedIsbns.ZeytinAgaci, Title = "Zeytin Ağacı", Author = "Mert Demir", PriceTry = 75.50m, PublishedYear = 2021 });
        await db.SaveChangesAsync();
    }
}

/// <summary>Seed kitapların ISBN'leri. Testler seed kitabı bu sabitlerle bulur (Id'yi veritabanı atar).</summary>
public static class SeedIsbns
{
    public const string Ada = "978-975-100-001";
    public const string KayipZaman = "978-975-100-002";
    public const string ZeytinAgaci = "978-975-100-003";
}
