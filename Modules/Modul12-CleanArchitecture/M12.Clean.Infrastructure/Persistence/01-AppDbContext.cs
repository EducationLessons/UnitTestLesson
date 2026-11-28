using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Orders;
using M12.Clean.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace M12.Clean.Infrastructure.Persistence;

/// <summary>
/// Zengin modeli EF Core ile eşlemek: private setter'lar, private constructor'lar ve
/// _lines alanı (backing field) EF tarafından doğrudan kullanılır. Domain EF'i bilmez.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.OwnsMany(o => o.Lines, line =>
            {
                line.WithOwner().HasForeignKey("OrderId");
                line.Property<int>("Id");
                line.HasKey("Id");
                line.Ignore(l => l.LineTotal);
            });
            order.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
