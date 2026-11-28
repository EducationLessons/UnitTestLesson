using M11.Layered.Core.Entities;

namespace M11.Layered.Core.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id);
    void Update(Product product);
}
