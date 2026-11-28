using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Messaging;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using WireMock.Server;

namespace M09.IntegrationApi.Tests.Infrastructure;

/// <summary>
/// KONU 03–04 — "WebApplicationFactory API'yi bellekte ayağa kaldırır" ve
///              "Test ortamı için servisleri değiştir"
///
/// Bu fabrika:
///   • GERÇEK Program.cs başlangıç yolunu çalıştırır (DI kayıtları, middleware, routing),
///   • veritabanını SQLite in-memory ile değiştirir,
///   • dış kur servisini WireMock.Net'e yönlendirir,
///   • test kimlik doğrulama şemasını ekler,
///   • RabbitMQ kuyruğunu bellek içi bir sahteyle değiştirir (bu testlerin konusu HTTP hattı),
///   • gerçek saati FakeTimeProvider ile değiştirir (KONU 08: arka plan servisi).
///
/// ÜRETİM KODU HİÇ DEĞİŞMEZ — tüm değişiklik test tarafındadır.
///
/// SQLite in-memory notu:
/// Bağlantı KAPANIRSA veritabanı silinir. Bu yüzden bağlantıyı fabrika
/// yaşadığı sürece AÇIK tutuyoruz.
/// </summary>
public sealed class BooksApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private SqliteConnection? _connection;

    /// <summary>Dış kur servisini taklit eden GERÇEK bir HTTP sunucusu.</summary>
    public WireMockServer CurrencyServer { get; private set; } = null!;

    /// <summary>
    /// Host'un kullandığı saat. Test "Advance" demedikçe zaman ilerlemez;
    /// bu yüzden arka plan servisi diğer testlerin arasında kendiliğinden çalışmaz.
    /// </summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 3, 14, 9, 0, 0, TimeSpan.Zero));

    /// <summary>Host'un kullandığı sahte kuyruk: yayınlanan mesajları bellekte tutar.</summary>
    public InMemoryQueueService Queue { get; } = new();

    public Task InitializeAsync()
    {
        // Rastgele bir portta gerçek bir HTTP sunucusu başlatıyoruz.
        CurrencyServer = WireMockServer.Start();
        return Task.CompletedTask;
    }

    public new Task DisposeAsync()
    {
        CurrencyServer.Stop();
        CurrencyServer.Dispose();
        _connection?.Dispose();
        return Task.CompletedTask;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ortamı test olarak işaretlemek, üretim davranışlarını (HTTPS zorlama,
        // gerçek yapılandırma dosyaları vb.) devre dışı bırakmayı kolaylaştırır.
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Dış servisin adresini WireMock sunucusuna yönlendiriyoruz.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Currency:BaseAddress"] = CurrencyServer.Url,
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // --- Veritabanını değiştir -------------------------------------
            // Üretimdeki DbContext kaydını kaldırıp SQLite in-memory ile değiştiriyoruz.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open(); // Kapanırsa veritabanı yok olur!

            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

            // --- Saati değiştir (KONU 08) -----------------------------------
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // --- Kuyruğu değiştir -------------------------------------------
            // Bu fabrikanın testleri HTTP hattını test eder; RabbitMQ gerekmesin.
            // Gerçek kuyruk testi → 11-RabbitMqQueueServiceTests.cs
            services.RemoveAll<IQueueService>();
            services.AddSingleton<IQueueService>(Queue);

            // --- Kimlik doğrulamayı değiştir -------------------------------
            services
                .AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName, _ => { });

            // --- Şemayı oluştur --------------------------------------------
            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
        });
    }

    /// <summary>Testlerin veri hazırlamak/doğrulamak için kullandığı bağlam.</summary>
    public AppDbContext CreateDbContext()
    {
        var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    /// <summary>Her testin BAŞINDA veriyi temizler — testler arası izolasyon.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var db = CreateDbContext();
        await db.Reservations.ExecuteDeleteAsync();
        await db.Books.ExecuteDeleteAsync();

        // BookService tek kitap okumalarını önbelleğe alır ve önbellek host boyunca yaşar.
        // Temizlemezsek önceki testin kitabı (aynı Id ile) bu teste SIZAR.
        ((MemoryCache)Services.GetRequiredService<IMemoryCache>()).Clear();
    }

    /// <summary>Senaryo verisini ekler (yalnızca gerekeni!).</summary>
    public async Task SeedAsync(params Book[] books)
    {
        await using var db = CreateDbContext();
        db.Books.AddRange(books);
        await db.SaveChangesAsync();
    }
}

/// <summary>
/// IQueueService'in bellek içi sahtesi (fake): mesajı hiçbir yere göndermez, listede tutar.
/// HTTP hattı testleri RabbitMQ'ya ihtiyaç duymadan çalışsın diye var.
/// </summary>
public sealed class InMemoryQueueService : IQueueService
{
    private readonly List<(string QueueName, object Message)> _published = [];

    public IReadOnlyList<(string QueueName, object Message)> Published
    {
        get
        {
            lock (_published)
            {
                return _published.ToList();
            }
        }
    }

    public Task PublishAsync<T>(string queueName, T message, CancellationToken cancellationToken = default)
    {
        lock (_published)
        {
            _published.Add((queueName, message!));
        }

        return Task.CompletedTask;
    }
}
