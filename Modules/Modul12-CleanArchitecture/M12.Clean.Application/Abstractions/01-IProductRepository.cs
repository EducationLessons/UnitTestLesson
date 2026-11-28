using M12.Clean.Domain.Products;

namespace M12.Clean.Application.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
}
