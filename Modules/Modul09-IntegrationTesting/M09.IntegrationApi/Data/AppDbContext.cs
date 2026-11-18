using M09.IntegrationApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace M09.IntegrationApi.Data;

/// <summary>
/// Uygulamanın EF Core bağlamı.
///
/// KONU 05'in kalbi: burada tanımlanan BENZERSİZ İNDEKS gibi kısıtlar
/// yalnızca İLİŞKİSEL bir sağlayıcıda gerçekten zorunlu kılınır.
/// EF InMemory sağlayıcısı bunları görmezden gelir — bu yüzden
/// veritabanı davranışını InMemory ile test etmek YANILTICIDIR.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();

    public DbSet<BookReservation> Reservations => Set<BookReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(x => x.Id);

            // İlişkisel kısıt: aynı ISBN iki kez eklenemez.
            entity.HasIndex(x => x.Isbn).IsUnique();

            entity.Property(x => x.Isbn).IsRequired().HasMaxLength(20);
            entity.Property(x => x.Title).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Author).IsRequired().HasMaxLength(100);

            // SQLite decimal'i doğrudan desteklemez; dönüştürücü ile netleştiriyoruz.
            // Fiyat KURUŞ olarak tam sayıda (INTEGER) saklanır: kesin ve sıralanabilir.
            // double KULLANMAYIN: .NET 11'den itibaren (decimal)189.9d dönüşümü tam ikili
            // değeri verir (189.90000000000000568...); para değeri gidiş-dönüşte bozulur.
            entity.Property(x => x.PriceTry).HasConversion(
                tl => (long)decimal.Round(tl * 100m, MidpointRounding.AwayFromZero),
                kurus => kurus / 100m);
        });

        modelBuilder.Entity<BookReservation>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CustomerEmail).IsRequired().HasMaxLength(200);

            // SQLite DateTimeOffset karşılaştırmasını (<=) sorguya çeviremez;
            // UTC tick sayısı olarak saklayınca karşılaştırma veritabanında yapılır.
            entity.Property(x => x.ExpiresAtUtc)
                .HasConversion(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));
        });
    }
}
