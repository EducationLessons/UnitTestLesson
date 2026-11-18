using M10.ContainerApi.Caching;
using M10.ContainerApi.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace M10.ContainerApi.Tests.Infrastructure;

/// <summary>
/// KONU 01–05 — Testcontainers'ın çekirdeği.
///
///   • Tek kullanımlık GERÇEK altyapı (PostgreSQL + Redis),
///   • lokal ve CI'da AYNI kurulum,
///   • rastgele host portu + AÇIK hazır olma kontrolü (sabit gecikme YOK),
///   • IAsyncLifetime ile yaşam döngüsü yönetimi,
///   • MIGRATION'lar testin parçası,
///   • testler arası sıfırlama Respawn ile (KONU 05).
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

    // KONU 05 — Respawn, açık bir bağlantı üzerinden çalışır ve tablo listesini
    // (yabancı anahtar sırasıyla) bir kez çıkarıp önbelleğe alır.
    private NpgsqlConnection _respawnConnection = null!;
    private Respawner _respawner = null!;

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

        // KONU 05 — Respawner MIGRATION'LARDAN SONRA, fixture başına BİR KEZ kurulur.
        // Şema artık hazır; Respawn hangi tabloları hangi sırayla temizleyeceğini
        // şimdi çıkarır. Migration geçmişi tablosu ASLA silinmemeli — yoksa EF
        // bir sonraki MigrateAsync'te şemayı yeniden kurmaya çalışır.
        _respawnConnection = new NpgsqlConnection(PostgresConnectionString);
        await _respawnConnection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_respawnConnection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"],
        });

        await SeedReferenceDataAsync();
    }

    public async Task DisposeAsync()
    {
        // Temizlik GARANTİLİ olmalı: sızan container CI ajanını doldurur.
        await _respawnConnection.DisposeAsync();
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
    /// KONU 03 + 05 — Paylaşılan kaynak DETERMİNİSTİK SIFIRLAMA ister.
    ///
    /// ANA YÖNTEM: Respawn. Şemaya dokunmaz, sadece SATIRLARI siler; tabloları
    /// yabancı anahtar sırasıyla kendisi bulur. Yeni tablo eklendiğinde bu metodu
    /// güncellemeniz GEREKMEZ — elle yazılan TRUNCATE'in en büyük zayıflığı budur.
    ///
    /// DİKKAT: Respawn kimlik (identity) sayacını SIFIRLAMAZ. Testleriniz
    /// "Id == 1" gibi değerlere güvenmemeli (bkz. RespawnResetTests).
    /// </summary>
    public Task ResetDatabaseAsync() => _respawner.ResetAsync(_respawnConnection);

    /// <summary>
    /// KONU 05 — ELLE YAPILAN ALTERNATİF: TRUNCATE ... RESTART IDENTITY.
    /// Tabloyu VE kimlik sayacını sıfırlar. Bedeli: her yeni tabloda bu SQL'i
    /// elle güncellemeniz gerekir. Respawn'ın otomatikleştirdiği iş tam olarak budur.
    /// </summary>
    public async Task TruncateDatabaseAsync()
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
