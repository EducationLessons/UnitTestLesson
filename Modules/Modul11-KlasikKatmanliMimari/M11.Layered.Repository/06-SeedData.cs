using M11.Layered.Core.Entities;

namespace M11.Layered.Repository;

/// <summary>Geliştirme ortamı için örnek veri. Testler kendi verisini kendisi hazırlar.</summary>
public static class SeedData
{
    public static void Seed(AppDbContext db)
    {
        if (db.Products.Any()) return;

        db.Products.AddRange(
            new Product { Name = "Klavye", Price = 400m, Stock = 20 },
            new Product { Name = "Mouse", Price = 150m, Stock = 50 },
            new Product { Name = "Monitör", Price = 3000m, Stock = 5 });

        db.Customers.AddRange(
            new Customer { Name = "Ayşe", Email = "ayse@ornek.com", IsVip = false },
            new Customer { Name = "Mehmet", Email = "mehmet@ornek.com", IsVip = true });

        db.SaveChanges();
    }
}
