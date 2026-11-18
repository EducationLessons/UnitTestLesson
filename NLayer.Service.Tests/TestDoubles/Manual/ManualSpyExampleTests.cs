using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;
using System.Linq.Expressions;

namespace NLayer.Service.Tests;

/// <summary>
/// Manual Spy Example (Without Moq):
/// A spy manually implemented to record method calls, parameters, and call sequences.
/// Spies verify behavior by tracking what happened during test execution.
/// </summary>
public class ManualSpyExampleTests
{
    // Manual Spy Implementation - Records all method calls and parameters
    private class ProductRepositorySpy : IGenericRepository<Product>
    {
        // Spy properties to track calls
        public int AddAsyncCallCount { get; private set; }
        public int UpdateCallCount { get; private set; }
        public int RemoveCallCount { get; private set; }
        public int AddRangeAsyncCallCount { get; private set; }
        public int GetByIdAsyncCallCount { get; private set; }

        public List<Product> AddedProducts { get; } = new();
        public List<Product> UpdatedProducts { get; } = new();
        public List<Product> RemovedProducts { get; } = new();
        public List<int> RequestedIds { get; } = new();
        public List<IEnumerable<Product>> AddedRanges { get; } = new();

        // Track call sequence
        public List<string> CallSequence { get; } = new();

        private readonly Product? _productToReturn;

        public ProductRepositorySpy(Product? productToReturn = null)
        {
            _productToReturn = productToReturn;
        }

        public Task AddAsync(Product entity)
        {
            // Spy: Record the call
            AddAsyncCallCount++;
            AddedProducts.Add(entity);
            CallSequence.Add($"AddAsync(Id={entity.Id})");
            return Task.CompletedTask;
        }

        public void Update(Product entity)
        {
            // Spy: Record the call
            UpdateCallCount++;
            UpdatedProducts.Add(entity);
            CallSequence.Add($"Update(Id={entity.Id})");
        }

        public void Remove(Product entity)
        {
            // Spy: Record the call
            RemoveCallCount++;
            RemovedProducts.Add(entity);
            CallSequence.Add($"Remove(Id={entity.Id})");
        }

        public Task AddRangeAsync(IEnumerable<Product> entities)
        {
            // Spy: Record the call
            AddRangeAsyncCallCount++;
            AddedRanges.Add(entities);
            CallSequence.Add($"AddRangeAsync(Count={entities.Count()})");
            return Task.CompletedTask;
        }

        public Task<Product> GetByIdAsync(int id)
        {
            // Spy: Record the call
            GetByIdAsyncCallCount++;
            RequestedIds.Add(id);
            CallSequence.Add($"GetByIdAsync(Id={id})");
            return Task.FromResult(_productToReturn!);
        }

        // Other methods (not being spied on in these tests)
        public IQueryable<Product> GetAll() => new List<Product>().AsQueryable();
        public IQueryable<Product> Where(Expression<Func<Product, bool>> expression) => new List<Product>().AsQueryable();
        public Task<bool> AnyAsync(Expression<Func<Product, bool>> expression) => Task.FromResult(false);
        public void RemoveRange(IEnumerable<Product> entities) { }
    }

    // Manual Spy for UnitOfWork
    private class UnitOfWorkSpy : IUnitOfWork
    {
        public int CommitAsyncCallCount { get; private set; }
        public int CommitCallCount { get; private set; }
        public List<string> CallSequence { get; } = new();

        public Task CommitAsync()
        {
            CommitAsyncCallCount++;
            CallSequence.Add("CommitAsync");
            return Task.CompletedTask;
        }

        public void Commit()
        {
            CommitCallCount++;
            CallSequence.Add("Commit");
        }
    }

    [Fact]
    public void AddAsync_WithManualSpy_ShouldRecordMethodCall()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        service.AddAsync(product).Wait();

        // Assert - Spy verifies the method was called once
        Assert.Equal(1, spyRepository.AddAsyncCallCount);
        Assert.Equal(1, spyUnitOfWork.CommitAsyncCallCount);

        // Spy verifies the correct product was passed
        Assert.Single(spyRepository.AddedProducts);
        Assert.Equal(product.Id, spyRepository.AddedProducts[0].Id);
        Assert.Equal(product.Name, spyRepository.AddedProducts[0].Name);
    }

    [Fact]
    public void AddAsync_WithManualSpy_ShouldRecordCallSequence()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var product = new Product
        {
            Id = 5,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        service.AddAsync(product).Wait();

        // Assert - Spy verifies the call sequence
        Assert.Equal(2, spyRepository.CallSequence.Count + spyUnitOfWork.CallSequence.Count);
        Assert.Contains("AddAsync(Id=5)", spyRepository.CallSequence);
        Assert.Contains("CommitAsync", spyUnitOfWork.CallSequence);

        // Verify order: Repository should be called before UnitOfWork
        Assert.Single(spyRepository.CallSequence);
        Assert.Single(spyUnitOfWork.CallSequence);
    }

    [Fact]
    public void UpdateAsync_WithManualSpy_ShouldCaptureUpdatedProduct()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var product = new Product
        {
            Id = 10,
            Name = "Updated Product",
            Stock = 20,
            Price = 200
        };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        service.UpdateAsync(product).Wait();

        // Assert - Spy verifies the update was called
        Assert.Equal(1, spyRepository.UpdateCallCount);
        Assert.Equal(1, spyUnitOfWork.CommitAsyncCallCount);

        // Spy captured the updated product
        Assert.Single(spyRepository.UpdatedProducts);
        Assert.Equal(product.Id, spyRepository.UpdatedProducts[0].Id);
        Assert.Equal(product.Name, spyRepository.UpdatedProducts[0].Name);
        Assert.Equal(product.Stock, spyRepository.UpdatedProducts[0].Stock);

        // Verify call sequence
        Assert.Contains("Update(Id=10)", spyRepository.CallSequence);
    }

    [Fact]
    public void RemoveAsync_WithManualSpy_ShouldCaptureRemovedProduct()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var product = new Product
        {
            Id = 99,
            Name = "Product to Remove",
            Stock = 1,
            Price = 10
        };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        service.RemoveAsync(product).Wait();

        // Assert - Spy verifies the removal
        Assert.Equal(1, spyRepository.RemoveCallCount);
        Assert.Single(spyRepository.RemovedProducts);

        // Spy captured the exact product that was removed
        var removedProduct = spyRepository.RemovedProducts[0];
        Assert.Equal(99, removedProduct.Id);
        Assert.Equal("Product to Remove", removedProduct.Name);

        // Verify the call was recorded
        Assert.Contains("Remove(Id=99)", spyRepository.CallSequence);
    }

    [Fact]
    public void AddRangeAsync_WithManualSpy_ShouldCaptureAllProducts()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 },
            new Product { Id = 3, Name = "Product 3", Stock = 30, Price = 300 }
        };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        service.AddRangeAsync(products).Wait();

        // Assert - Spy verifies the call count
        Assert.Equal(1, spyRepository.AddRangeAsyncCallCount);
        Assert.Equal(1, spyUnitOfWork.CommitAsyncCallCount);

        // Spy captured all products
        Assert.Single(spyRepository.AddedRanges);
        var capturedRange = spyRepository.AddedRanges[0].ToList();
        Assert.Equal(3, capturedRange.Count);
        Assert.Equal("Product 1", capturedRange[0].Name);
        Assert.Equal("Product 2", capturedRange[1].Name);
        Assert.Equal("Product 3", capturedRange[2].Name);

        // Verify call sequence
        Assert.Contains("AddRangeAsync(Count=3)", spyRepository.CallSequence);
    }

    [Fact]
    public void GetByIdAsync_WithManualSpy_ShouldRecordRequestedIds()
    {
        // Arrange
        var expectedProduct = new Product { Id = 42, Name = "Product 42", Stock = 5, Price = 50 };
        var spyRepository = new ProductRepositorySpy(productToReturn: expectedProduct);
        var spyUnitOfWork = new UnitOfWorkSpy();

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act
        var result = service.GetByIdAsync(42).Result;

        // Assert - Spy recorded which ID was requested
        Assert.Equal(1, spyRepository.GetByIdAsyncCallCount);
        Assert.Single(spyRepository.RequestedIds);
        Assert.Equal(42, spyRepository.RequestedIds[0]);

        // Verify the result
        Assert.Equal(42, result.Id);
        Assert.Equal("Product 42", result.Name);

        // Verify call was recorded
        Assert.Contains("GetByIdAsync(Id=42)", spyRepository.CallSequence);
    }

    [Fact]
    public void MultipleOperations_WithManualSpy_ShouldRecordCompleteSequence()
    {
        // Arrange
        var spyRepository = new ProductRepositorySpy();
        var spyUnitOfWork = new UnitOfWorkSpy();

        var product1 = new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 };
        var product2 = new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 };

        var service = new Service<Product>(spyRepository, spyUnitOfWork);

        // Act - Multiple operations
        service.AddAsync(product1).Wait();
        service.UpdateAsync(product2).Wait();
        service.RemoveAsync(product1).Wait();

        // Assert - Spy recorded all operations
        Assert.Equal(1, spyRepository.AddAsyncCallCount);
        Assert.Equal(1, spyRepository.UpdateCallCount);
        Assert.Equal(1, spyRepository.RemoveCallCount);
        Assert.Equal(3, spyUnitOfWork.CommitAsyncCallCount);

        // Verify complete call sequence
        Assert.Equal(3, spyRepository.CallSequence.Count);
        Assert.Equal("AddAsync(Id=1)", spyRepository.CallSequence[0]);
        Assert.Equal("Update(Id=2)", spyRepository.CallSequence[1]);
        Assert.Equal("Remove(Id=1)", spyRepository.CallSequence[2]);
    }
}
