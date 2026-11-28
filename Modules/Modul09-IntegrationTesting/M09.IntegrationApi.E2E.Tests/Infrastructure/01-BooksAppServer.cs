using M09.IntegrationApi.Data;
using M09.IntegrationApi.Domain;
using M09.IntegrationApi.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace M09.IntegrationApi.E2E.Tests.Infrastructure;

/// <summary>
/// KONU 10 — "Uçtan uca testler: gerçek host + gerçek tarayıcı"
///
/// BooksApiFactory (KONU 03) uygulamayı BELLEKTE (TestServer) çalıştırır; oraya
/// bir tarayıcı bağlanamaz. Burada .NET 10'un <c>UseKestrel()</c> desteğiyle
/// aynı Program.cs GERÇEK bir TCP portunda ayağa kalkar ve Playwright'ın
/// Chromium'u bu adrese gider.
///
/// Değiştirilen tek şey veritabanı (paylaşımlı SQLite in-memory). Kestrel istekleri
/// paralel iş parçacıklarında işler; bu yüzden tek bağlantı paylaşmak yerine her
/// DbContext kendi bağlantısını açar, "_keepAlive" ise veritabanını hayatta tutar.
///
/// Tarayıcı kurulumu: ilk çalıştırmada Chromium otomatik indirilir (~150 MB).
/// PowerShell (playwright.ps1) gerekmez; sonraki çalıştırmalar önbellekten gelir.
/// </summary>
public sealed class BooksAppServer : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _keepAlive = new(ConnectionString);
    private const string ConnectionString = "DataSource=m09-e2e;Mode=Memory;Cache=Shared";

    public string BaseUrl { get; private set; } = string.Empty;

    public Task InitializeAsync()
    {
        // Tarayıcı yoksa indirir, varsa hiçbir şey yapmaz (hızlı).
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Playwright tarayıcı kurulumu başarısız (çıkış kodu {exitCode}).");
        }

        _keepAlive.Open();
        // Port 0 = işletim sistemi boş bir port seçer → paralel CI işlerinde çakışma olmaz.
        UseKestrel(0);
        StartServer();
        BaseUrl = Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return Task.CompletedTask;
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(ConnectionString));

            // E2E testleri tarayıcı yolculuğunu test eder; RabbitMQ gerekmesin.
            services.RemoveAll<IQueueService>();
            services.AddSingleton<IQueueService, NoOpQueueService>();

            using var scope = services.BuildServiceProvider().CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        });
    }

    /// <summary>Her testin BAŞINDA veriyi temizler — testler arası izolasyon.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Reservations.ExecuteDeleteAsync();
        await db.Books.ExecuteDeleteAsync();

        // BookService'in önbelleği host boyunca yaşar; önceki testin kitabı sızmasın.
        ((MemoryCache)Services.GetRequiredService<IMemoryCache>()).Clear();
    }

    /// <summary>Senaryo verisini doğrudan veritabanına ekler (UI'dan değil: hızlı ve kararlı).</summary>
    public async Task SeedAsync(params Book[] books)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Books.AddRange(books);
        await db.SaveChangesAsync();
    }

    /// <summary>Mesajı yutup hiçbir şey yapmayan kuyruk.</summary>
    private sealed class NoOpQueueService : IQueueService
    {
        public Task PublishAsync<T>(string queueName, T message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
