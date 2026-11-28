using M11.Layered.Core.Entities;
using M11.Layered.Repository;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace M11.Layered.Integration.Tests.Infrastructure;

/// <summary>
/// API'yi GERÇEK controller → service → repository zinciriyle bellekte ayağa kaldırır.
/// Tek değişiklik: veritabanı SQLite in-memory (bağlantı açık kaldıkça yaşar).
/// </summary>
public sealed class LayeredApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            _connection.Open();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public AppDbContext CreateDbContext() =>
        Services.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();

    /// <summary>Her testten önce: tabloları boşalt ve senaryonun ihtiyaç duyduğu veriyi ekle.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();

        db.Customers.AddRange(
            new Customer { Id = 1, Name = "Ayşe", Email = "ayse@ornek.com", IsVip = false },
            new Customer { Id = 2, Name = "Mehmet", Email = "mehmet@ornek.com", IsVip = true });
        db.Products.AddRange(
            new Product { Id = 10, Name = "Klavye", Price = 400m, Stock = 5 },
            new Product { Id = 20, Name = "Mouse", Price = 150m, Stock = 1 });
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
