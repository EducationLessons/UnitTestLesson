using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Products;

namespace M12.Clean.Infrastructure.Persistence;

/// <summary>Geliştirme ortamı için örnek veri. Testler kendi verisini kendisi hazırlar.</summary>
public static class SeedData
{
    public static void Seed(AppDbContext db)
    {
        if (db.Products.Any()) return;

        db.Products.AddRange(
            new Product("Klavye", 400m, 20),
            new Product("Mouse", 150m, 50),
            new Product("Monitör", 3000m, 5));

        db.Customers.AddRange(
            new Customer("Ayşe", "ayse@ornek.com", isVip: false),
            new Customer("Mehmet", "mehmet@ornek.com", isVip: true));

        db.SaveChanges();
    }
}
