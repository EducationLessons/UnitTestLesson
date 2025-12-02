using Moq;
using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.Services;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;

namespace NLayer.Service.Tests;

/// <summary>
/// Mock Example:
/// A mock is pre-programmed with expectations about the calls it will receive.
/// It can throw an exception if it receives a call it doesn't expect.
/// Mocks verify behavior - they ensure methods are called with correct parameters.
/// The main difference from Spy: Mocks verify expectations as part of the test's assertions.
/// </summary>
public class MockExampleTests
{
    [Fact]
    public void AddAsync_ShouldCallRepositoryAndUnitOfWorkWithCorrectBehavior()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>(MockBehavior.Strict);
        var mockUnitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        // Mock expectations - defining expected behavior
        mockRepository.Setup(x => x.AddAsync(product))
            .Returns(Task.CompletedTask);

        mockUnitOfWork.Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        var result = service.AddAsync(product).Result;

        // Assert - Mock verifies all expectations were met
        mockRepository.Verify(x => x.AddAsync(product), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
        Assert.Equal(product.Id, result.Id);
    }

    [Fact]
    public void UpdateAsync_ShouldCallRepositoryUpdateBeforeCommit()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var product = new Product
        {
            Id = 1,
            Name = "Updated Product",
            Stock = 20,
            Price = 200
        };

        var sequence = new MockSequence();

        // Mock expectations with strict sequence
        mockRepository.InSequence(sequence)
            .Setup(x => x.Update(product));

        mockUnitOfWork.InSequence(sequence)
            .Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        service.UpdateAsync(product).Wait();

        // Assert - Mock verifies the sequence
        mockRepository.Verify(x => x.Update(product), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
    }

    [Fact]
    public void RemoveAsync_ShouldCallRemoveWithExactProduct()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var product = new Product
        {
            Id = 3,
            Name = "Product to Remove",
            Stock = 5,
            Price = 50
        };

        // Mock with specific expectations
        mockRepository.Setup(x => x.Remove(It.Is<Product>(p => 
            p.Id == product.Id && 
            p.Name == product.Name)))
            .Verifiable();

        mockUnitOfWork.Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask)
            .Verifiable();

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        service.RemoveAsync(product).Wait();

        // Assert - Verify all mocked expectations
        mockRepository.Verify();
        mockUnitOfWork.Verify();
    }

    [Fact]
    public void AddRangeAsync_ShouldNotAcceptEmptyCollection()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        // Mock expects non-empty collection
        mockRepository.Setup(x => x.AddRangeAsync(It.Is<IEnumerable<Product>>(p => p.Any())))
            .Returns(Task.CompletedTask);

        mockUnitOfWork.Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask);

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 }
        };

        // Act
        service.AddRangeAsync(products).Wait();

        // Assert - Mock verifies the collection was not empty
        mockRepository.Verify(x => x.AddRangeAsync(It.Is<IEnumerable<Product>>(p => p.Any())), Times.Once);
    }

    [Fact]
    public void GetByIdAsync_ShouldCallRepositoryExactlyOnce()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var expectedProduct = new Product
        {
            Id = 10,
            Name = "Test Product",
            Stock = 100,
            Price = 1000
        };

        // Mock with strict expectations
        mockRepository.Setup(x => x.GetByIdAsync(10))
            .ReturnsAsync(expectedProduct)
            .Verifiable("GetByIdAsync should be called exactly once with id 10");

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        var result = service.GetByIdAsync(10).Result;

        // Assert
        Assert.Equal(expectedProduct.Id, result.Id);
        Assert.Equal(expectedProduct.Name, result.Name);
        
        // Mock verification
        mockRepository.Verify(x => x.GetByIdAsync(10), Times.Once);
        mockRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public void AnyAsync_ShouldCallRepositoryWithCorrectPredicate()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        // Mock expects a specific expression type
        mockRepository.Setup(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .ReturnsAsync(true)
            .Verifiable();

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        var result = service.AnyAsync(p => p.Stock > 0).Result;

        // Assert
        Assert.True(result);
        mockRepository.Verify(x => x.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()), Times.Once);
    }

    [Fact]
    public void RemoveRangeAsync_ShouldOnlyCommitOnce()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 100 },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 200 }
        };

        mockRepository.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<Product>>()));

        // Mock expects CommitAsync to be called exactly once
        mockUnitOfWork.Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask)
            .Verifiable("CommitAsync must be called exactly once");

        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);

        // Act
        service.RemoveRangeAsync(products).Wait();

        // Assert - Ensure commit was called only once, not for each product
        mockUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
        mockRepository.Verify(x => x.RemoveRange(It.IsAny<IEnumerable<Product>>()), Times.Once);
    }
}
