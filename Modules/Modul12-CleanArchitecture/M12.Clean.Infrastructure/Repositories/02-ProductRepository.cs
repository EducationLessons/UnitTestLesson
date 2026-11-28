using M12.Clean.Application.Abstractions;
using M12.Clean.Domain.Products;
using M12.Clean.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace M12.Clean.Infrastructure.Repositories;

public sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        return await db.Products.Where(p => idList.Contains(p.Id)).ToListAsync(cancellationToken);
    }
}
