using M11.Layered.Core.Entities;
using M11.Layered.Core.Repositories;

namespace M11.Layered.Repository.Repositories;

public sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(int id) => await db.Products.FindAsync(id);

    public void Update(Product product) => db.Products.Update(product);
}
