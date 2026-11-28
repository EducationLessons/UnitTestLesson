using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Products;
using M12.Clean.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace M12.Clean.Integration.Tests.Infrastructure;

/// <summary>
/// API'yi GERÇEK Application + Infrastructure ile bellekte ayağa kaldırır.
/// İki değişiklik: SQLite in-memory veritabanı ve FakeTimeProvider.
/// Saat DI'dan geldiği için integration testte de "zamanı ileri sarabiliriz".
/// </summary>
public sealed class CleanApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 3, 14, 9, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            _connection.Open();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public AppDbContext CreateDbContext() =>
        Services.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();

    /// <summary>
    /// Her testten önce: şemayı sıfırla ve senaryo verisini ekle.
    /// Saat SIFIRLANMAZ (FakeTimeProvider geriye gidemez); testler zamanı göreli ilerletir (Advance).
    /// </summary>
    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();

        db.Customers.AddRange(
            new Customer("Ayşe", "ayse@ornek.com", isVip: false, id: 1),
            new Customer("Mehmet", "mehmet@ornek.com", isVip: true, id: 2));
        db.Products.AddRange(
            new Product("Klavye", 400m, stock: 5, id: 10),
            new Product("Mouse", 150m, stock: 1, id: 20));
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
