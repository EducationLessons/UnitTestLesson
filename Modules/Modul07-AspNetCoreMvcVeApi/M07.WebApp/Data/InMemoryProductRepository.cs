using System.Collections.Concurrent;
using M07.WebApp.Domain;

namespace M07.WebApp.Data;

/// <summary>Demo/geliştirme için bellek içi depo.</summary>
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<int, Product> _products = new();
    private int _nextId;

    public InMemoryProductRepository()
    {
        AddAsync("Mekanik Klavye", 750m, 10).GetAwaiter().GetResult();
        AddAsync("Kablosuz Mouse", 250m, 25).GetAwaiter().GetResult();
    }

    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Product>>(_products.Values.OrderBy(p => p.Id).ToList());

    public Task<Product?> GetAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_products.GetValueOrDefault(id));

    public Task<Product> AddAsync(string name, decimal price, int stock, CancellationToken cancellationToken = default)
    {
        var id = Interlocked.Increment(ref _nextId);
        var product = new Product(id, name, price, stock);
        _products[id] = product;
        return Task.FromResult(product);
    }

    public Task<bool> UpdateAsync(int id, string name, decimal price, int stock, CancellationToken cancellationToken = default)
    {
        if (!_products.TryGetValue(id, out var product))
        {
            return Task.FromResult(false);
        }

        product.Update(name, price, stock);
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_products.TryRemove(id, out _));
}
