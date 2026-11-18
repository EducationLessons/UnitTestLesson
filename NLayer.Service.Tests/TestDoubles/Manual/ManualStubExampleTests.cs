using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;
using System.Linq.Expressions;

namespace NLayer.Service.Tests;

/// <summary>
/// Manual Stub Example (Without Moq):
/// A stub manually implemented to provide predefined responses.
/// Stubs return hardcoded data and don't care about how they're called.
/// </summary>
public class ManualStubExampleTests
{
    // Manual Stub Implementation - Returns predefined data
    private class ProductRepositoryStub : IGenericRepository<Product>
    {
        private readonly Product? _productToReturn;
        private readonly List<Product> _productsToReturn;

        public ProductRepositoryStub(Product? productToReturn = null, List<Product>? productsToReturn = null)
        {
            _productToReturn = productToReturn;
            _productsToReturn = productsToReturn ?? new List<Product>();
        }

        public Task<Product> GetByIdAsync(int id)
        {
            // Stub: Always returns the predefined product
            return Task.FromResult(_productToReturn!);
        }

        public Task<bool> AnyAsync(Expression<Func<Product, bool>> expression)
        {
            // Stub: Always returns true
            return Task.FromResult(true);
        }

        public IQueryable<Product> GetAll()
        {
            // Stub: Returns predefined list
            return _productsToReturn.AsQueryable();
        }

        public IQueryable<Product> Where(Expression<Func<Product, bool>> expression)
        {
            // Stub: Returns filtered predefined list
            return _productsToReturn.AsQueryable().Where(expression);
        }

        // These methods don't need real implementation for stubs
        public Task AddAsync(Product entity) => Task.CompletedTask;
        public Task AddRangeAsync(IEnumerable<Product> entities) => Task.CompletedTask;
        public void Update(Product entity) { }
        public void Remove(Product entity) { }
        public void RemoveRange(IEnumerable<Product> entities) { }
    }

    // Manual Stub for UnitOfWork - Does nothing, just completes
    private class UnitOfWorkStub : IUnitOfWork
    {
        public Task CommitAsync() => Task.CompletedTask;
        public void Commit() { }
    }

    [Fact]
    public void GetByIdAsync_WithManualStub_ShouldReturnPredefinedProduct()
    {
        // Arrange
        var expectedProduct = new Product
        {
            Id = 1,
            Name = "Stubbed Product",
            Stock = 100,
            Price = 999.99m
        };

        // Manual stub that returns predefined data
        var stubRepository = new ProductRepositoryStub(productToReturn: expectedProduct);
        var stubUnitOfWork = new UnitOfWorkStub();

        var service = new Service<Product>(stubRepository, stubUnitOfWork);

        // Act
        var result = service.GetByIdAsync(1).Result;

        // Assert - Verifying the stubbed data is returned
        Assert.NotNull(result);
        Assert.Equal(expectedProduct.Id, result.Id);
        Assert.Equal(expectedProduct.Name, result.Name);
        Assert.Equal(expectedProduct.Stock, result.Stock);
        Assert.Equal(expectedProduct.Price, result.Price);
    }

    [Fact]
    public void AnyAsync_WithManualStub_ShouldAlwaysReturnTrue()
    {
        // Arrange
        var stubRepository = new ProductRepositoryStub();
        var stubUnitOfWork = new UnitOfWorkStub();

        var service = new Service<Product>(stubRepository, stubUnitOfWork);

        // Act
        var result = service.AnyAsync(p => p.Name == "Any Name").Result;

        // Assert - Stub always returns true regardless of condition
        Assert.True(result);
    }

    [Fact]
    public void Where_WithManualStub_ShouldReturnPredefinedFilteredList()
    {
        // Arrange
        var stubbedProducts = new List<Product>
        {
            new Product { Id = 1, Name = "Product A", Stock = 5, Price = 50 },
            new Product { Id = 2, Name = "Product B", Stock = 15, Price = 150 },
            new Product { Id = 3, Name = "Product C", Stock = 25, Price = 250 }
        };

        var stubRepository = new ProductRepositoryStub(productsToReturn: stubbedProducts);
        var stubUnitOfWork = new UnitOfWorkStub();

        var service = new Service<Product>(stubRepository, stubUnitOfWork);

        // Act
        var result = service.Where(p => p.Stock > 10).ToList();

        // Assert - Stub returns filtered predefined data
        Assert.Equal(2, result.Count);
        Assert.Equal("Product B", result[0].Name);
        Assert.Equal("Product C", result[1].Name);
    }

    [Fact]
    public void UpdateAsync_WithManualStub_ShouldCompleteWithoutError()
    {
        // Arrange
        var stubRepository = new ProductRepositoryStub();
        var stubUnitOfWork = new UnitOfWorkStub();

        var service = new Service<Product>(stubRepository, stubUnitOfWork);

        var product = new Product
        {
            Id = 1,
            Name = "Updated Product",
            Stock = 50,
            Price = 500
        };

        // Act & Assert - Stub does nothing, just completes successfully
        var task = service.UpdateAsync(product);
        task.Wait();

        Assert.True(task.IsCompletedSuccessfully);
    }
}
