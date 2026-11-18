using Moq;
using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.Services;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;

namespace NLayer.Service.Tests;

/// <summary>
/// Spy Example:
/// A spy records information about how it was called (e.g., number of calls, parameters).
/// It can verify that certain methods were called with specific parameters.
/// Spies are used to verify indirect outputs of the system under test.
/// </summary>
public class SpyExampleTests
{
    [Fact]
    public void AddAsync_WhenCalled_ShouldCallRepositoryOnce()
    {
        // Arrange
        var spyRepository = new Mock<IGenericRepository<Product>>();
        var spyUnitOfWork = new Mock<IUnitOfWork>();

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        spyRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(spyRepository.Object, spyUnitOfWork.Object);

        // Act
        service.AddAsync(product).Wait();

        // Assert - Spy verifies the method was called
        spyRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
        spyUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
    }

    [Fact]
    public void AddAsync_ShouldCallMethodsInCorrectOrder()
    {
        // Arrange
        var spyRepository = new Mock<IGenericRepository<Product>>();
        var spyUnitOfWork = new Mock<IUnitOfWork>();

        var callSequence = new List<string>();

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        // Spy captures the call sequence
        spyRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback(() => callSequence.Add("AddAsync"))
            .Returns(Task.CompletedTask);

        spyUnitOfWork.Setup(x => x.CommitAsync())
            .Callback(() => callSequence.Add("CommitAsync"))
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(spyRepository.Object, spyUnitOfWork.Object);

        // Act
        service.AddAsync(product).Wait();

        // Assert - Spy verifies the call order
        Assert.Equal(2, callSequence.Count);
        Assert.Equal("AddAsync", callSequence[0]);
        Assert.Equal("CommitAsync", callSequence[1]);
    }

    [Fact]
    public void RemoveAsync_ShouldPassCorrectProductToRepository()
    {
        // Arrange
        var spyRepository = new Mock<IGenericRepository<Product>>();
        var spyUnitOfWork = new Mock<IUnitOfWork>();

        Product? capturedProduct = null;

        var productToRemove = new Product
        {
            Id = 5,
            Name = "Product to Remove",
            Stock = 1,
            Price = 50
        };

        // Spy captures the parameter
        spyRepository.Setup(x => x.Remove(It.IsAny<Product>()))
            .Callback<Product>(p => capturedProduct = p);

        var service = new Service<Product>(spyRepository.Object, spyUnitOfWork.Object);

        // Act
        service.RemoveAsync(productToRemove).Wait();

        // Assert - Spy verifies the correct parameter was passed
        Assert.NotNull(capturedProduct);
        Assert.Equal(productToRemove.Id, capturedProduct.Id);
        Assert.Equal(productToRemove.Name, capturedProduct.Name);
        spyRepository.Verify(x => x.Remove(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public void AddRangeAsync_ShouldCallRepositoryWithCorrectNumberOfProducts()
    {
        // Arrange
        var spyRepository = new Mock<IGenericRepository<Product>>();
        var spyUnitOfWork = new Mock<IUnitOfWork>();

        IEnumerable<Product>? capturedProducts = null;

        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 },
            new Product { Id = 3, Name = "Product 3", Stock = 30, Price = 300 }
        };

        // Spy captures the parameter
        spyRepository.Setup(x => x.AddRangeAsync(It.IsAny<IEnumerable<Product>>()))
            .Callback<IEnumerable<Product>>(p => capturedProducts = p)
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(spyRepository.Object, spyUnitOfWork.Object);

        // Act
        service.AddRangeAsync(products).Wait();

        // Assert - Spy verifies the correct collection was passed
        Assert.NotNull(capturedProducts);
        Assert.Equal(3, capturedProducts.Count());
        spyRepository.Verify(x => x.AddRangeAsync(It.IsAny<IEnumerable<Product>>()), Times.Once);
        spyUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
    }

    [Fact]
    public void UpdateAsync_ShouldNotCallCommitIfRepositoryThrows()
    {
        // Arrange
        var spyRepository = new Mock<IGenericRepository<Product>>();
        var spyUnitOfWork = new Mock<IUnitOfWork>();

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        // Repository throws exception
        spyRepository.Setup(x => x.Update(It.IsAny<Product>()))
            .Throws(new Exception("Repository error"));

        var service = new Service<Product>(spyRepository.Object, spyUnitOfWork.Object);

        // Act & Assert
        Assert.ThrowsAsync<Exception>(async () => await service.UpdateAsync(product)).Wait();

        // Spy verifies CommitAsync was never called due to exception
        spyUnitOfWork.Verify(x => x.CommitAsync(), Times.Never);
    }
}
