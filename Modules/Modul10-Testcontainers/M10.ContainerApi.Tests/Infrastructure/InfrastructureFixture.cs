using M10.ContainerApi.Caching;
using M10.ContainerApi.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace M10.ContainerApi.Tests.Infrastructure;

/// <summary>
/// KONU 01–04 — Testcontainers'ın çekirdeği.
///
///   • Tek kullanımlık GERÇEK altyapı (PostgreSQL + Redis),
///   • lokal ve CI'da AYNI kurulum,
///   • rastgele host portu + AÇIK hazır olma kontrolü (sabit gecikme YOK),
///   • IAsyncLifetime ile yaşam döngüsü yönetimi,
///   • MIGRATION'lar testin parçası.
///
/// YAŞAM DÖNGÜSÜ SEÇİMİ (KONU 03):
///   • Test başına container : en güçlü izolasyon, en yüksek maliyet.
///   • Collection fixture    : paylaşılan kaynak + deterministik SIFIRLAMA. ← burada bunu seçtik
///   • Dispose GARANTİLİ olmalı; aksi halde CI'da container sızıntısı olur.
///
/// İMAJ ETİKETİ AÇIKÇA SABİTLENİR (KONU 02): "postgres:17-alpine".
/// "latest" kullanmak, testlerin bir gün sizden habersiz kırılması demektir.
/// </summary>
public sealed class InfrastructureFixture : IAsyncLifetime
{
    // İmaj etiketi kurucuya AÇIKÇA veriliyor: "latest" asla kullanılmaz.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("tickets")
        .WithUsername("tester")
        .WithPassword("tester-parolasi")
        .WithCleanUp(true)                        // Test bitince container silinsin.
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine")
        .WithCleanUp(true)
        .Build();

    public string PostgresConnectionString => _postgres.GetConnectionString();

    public IConnectionMultiplexer Redis { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // İki container'ı PARALEL başlatıyoruz — süite saniyeler kazandırır.
        // StartAsync, container HAZIR OLANA KADAR bekler (wait strategy);
        // Thread.Sleep ile "umut ederek beklemek" yerine gözlemlenebilir koşul.
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        // allowAdmin: FLUSHDB gibi yönetim komutlarını kullanabilmek için.
        // Testler arası deterministik SIFIRLAMA buna dayanır; üretimde AÇMAYIN.
        var redisOptions = ConfigurationOptions.Parse(_redis.GetConnectionString());
        redisOptions.AllowAdmin = true;

        Redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);

        // KONU 04 — MIGRATION'LARI UYGULA.
        // EnsureCreated DEĞİL, Migrate kullanıyoruz: böylece testler
        // DAĞITIM YOLUNU da doğrular. Uyumsuz bir şema değişikliği burada patlar.
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        await SeedReferenceDataAsync();
    }

    public async Task DisposeAsync()
    {
        // Temizlik GARANTİLİ olmalı: sızan container CI ajanını doldurur.
        await Redis.DisposeAsync();
        await _redis.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>Bağlantı bilgisi ÇALIŞAN container'dan okunur — port rastgeledir.</summary>
    public TicketDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TicketDbContext>()
            .UseNpgsql(PostgresConnectionString)
            .Options;

        return new TicketDbContext(options);
    }

    public ITicketCache CreateCache() => new RedisTicketCache(Redis);

    /// <summary>
    /// KONU 04 — "Yalnızca REFERANS ve SENARYO verisini yükleyin".
    /// Üretim veritabanının kopyasını yüklemek testleri yavaş ve anlaşılmaz yapar.
    /// </summary>
    private Task SeedReferenceDataAsync() => Task.CompletedTask;

    /// <summary>
    /// KONU 03 — Paylaşılan kaynak DETERMİNİSTİK SIFIRLAMA ister.
    /// TRUNCATE ... RESTART IDENTITY, tabloyu ve kimlik sayacını sıfırlar;
    /// böylece her test aynı başlangıç noktasından başlar.
    /// </summary>
    public async Task ResetDatabaseAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE tickets RESTART IDENTITY CASCADE;");
    }

    /// <summary>Redis'i sıfırlar.</summary>
    public async Task ResetCacheAsync()
    {
        var endpoint = Redis.GetEndPoints().First();
        await Redis.GetServer(endpoint).FlushDatabaseAsync();
    }
}

/// <summary>
/// Container'lar PAHALIDIR. Collection fixture ile tüm test sınıfları
/// TEK bir PostgreSQL ve TEK bir Redis örneğini paylaşır.
///
/// Bedeli: bu koleksiyondaki sınıflar birbirine paralel çalışmaz.
/// Karşılığı: süit saniyeler yerine dakikalarca sürmez.
/// </summary>
[CollectionDefinition(Name)]
public sealed class InfrastructureCollection : ICollectionFixture<InfrastructureFixture>
{
    public const string Name = "Gerçek Altyapı";
}
