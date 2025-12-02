using MockQueryable.Moq;
using Moq;
using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.Services;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;

namespace NLayer.Service.Tests;

/// <summary>
/// Stub Example:
/// A stub provides canned answers to calls made during the test.
/// It doesn't respond to anything outside what's programmed for the test.
/// Stubs are used to provide indirect input to the system under test.
/// </summary>
public class StubExampleTests
{
    [Fact]
    public void GetByIdAsync_WhenProductExists_ShouldReturnProduct()
    {
        // Arrange
        var stubRepository = new Mock<IGenericRepository<Product>>();
        var stubUnitOfWork = new Mock<IUnitOfWork>();

        // Stub: Returns predefined data
        var stubProduct = new Product
        {
            Id = 1,
            Name = "Stubbed Product",
            Stock = 100,
            Price = 999.99m,
            CategoryId = 1
        };

        stubRepository.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(stubProduct);

        var service = new Service<Product>(stubRepository.Object, stubUnitOfWork.Object);

        // Act
        var result = service.GetByIdAsync(1).Result;

        // Assert
        Assert.Equal(stubProduct.Id, result.Id);
        Assert.Equal(stubProduct.Name, result.Name);
        Assert.Equal(stubProduct.Stock, result.Stock);
        Assert.Equal(stubProduct.Price, result.Price);
    }

    [Fact]
    public void AnyAsync_WithStubRepository_ShouldReturnPredefinedResult()
    {
        // Arrange
        var stubRepository = new Mock<IGenericRepository<Product>>();
        var stubUnitOfWork = new Mock<IUnitOfWork>();

        // Stub: Always returns true
        stubRepository.Setup(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .ReturnsAsync(true);

        var service = new Service<Product>(stubRepository.Object, stubUnitOfWork.Object);

        // Act
        var result = service.AnyAsync(p => p.Name == "Any Product").Result;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Where_WithStubRepository_ShouldReturnFilteredQueryable()
    {
        // Arrange
        var stubRepository = new Mock<IGenericRepository<Product>>();
        var stubUnitOfWork = new Mock<IUnitOfWork>();

        // Stub: Returns a predefined queryable
        var stubbedProducts = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 },
            new Product { Id = 3, Name = "Product 3", Stock = 30, Price = 300 }
        }.AsQueryable();

        stubRepository.Setup(x => x.Where(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .Returns((System.Linq.Expressions.Expression<Func<Product, bool>> predicate) => stubbedProducts.Where(predicate));

        var service = new Service<Product>(stubRepository.Object, stubUnitOfWork.Object);

        // Act
        var result = service.Where(p => p.Stock > 15).ToList();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Product 2", result[0].Name);
        Assert.Equal("Product 3", result[1].Name);
    }

    [Fact]
    public void UpdateAsync_WithStubUnitOfWork_ShouldComplete()
    {
        // Arrange
        var stubRepository = new Mock<IGenericRepository<Product>>();
        var stubUnitOfWork = new Mock<IUnitOfWork>();

        // Stub: UnitOfWork does nothing (just completes)
        stubUnitOfWork.Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(stubRepository.Object, stubUnitOfWork.Object);

        var product = new Product
        {
            Id = 1,
            Name = "Updated Product",
            Stock = 50,
            Price = 500
        };

        // Act & Assert (no exception should be thrown)
        var task = service.UpdateAsync(product);
        task.Wait();
        
        Assert.True(task.IsCompletedSuccessfully);
    }
}
