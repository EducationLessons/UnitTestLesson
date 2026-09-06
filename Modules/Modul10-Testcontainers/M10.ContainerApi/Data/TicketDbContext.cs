using M10.ContainerApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace M10.ContainerApi.Data;

/// <summary>
/// PostgreSQL'e özgü özellikler kullanan bağlam.
///
/// Dikkat edin: burada SQLite'ın veya EF InMemory'nin ASLA taklit edemeyeceği
/// şeyler var — dizi (text[]) sütunu, enum'un tamsayı eşlemesi, timestamptz
/// ve büyük/küçük harf DUYARLI LIKE davranışı.
///
/// İşte Testcontainers tam olarak bunun için var.
/// </summary>
public sealed class TicketDbContext(DbContextOptions<TicketDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("tickets");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Reference).IsRequired().HasMaxLength(20);
            entity.HasIndex(x => x.Reference).IsUnique();

            entity.Property(x => x.Subject).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CustomerEmail).IsRequired().HasMaxLength(200);

            entity.Property(x => x.Priority).HasConversion<int>();

            // PostgreSQL dizi sütunu: Npgsql List<string>'i text[] olarak eşler.
            entity.Property(x => x.Tags).HasColumnType("text[]");

            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        });
    }
}
