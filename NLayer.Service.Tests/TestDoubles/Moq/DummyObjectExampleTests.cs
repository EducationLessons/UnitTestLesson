using Microsoft.Extensions.Logging;
using Moq;
using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.Services;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;

namespace NLayer.Service.Tests;

/// <summary>
/// Dummy Object Example:
/// A dummy is passed around but never actually used. 
/// Usually they are just used to fill parameter lists.
/// </summary>
public class DummyObjectExampleTests
{
    [Fact]
    public void AddAsync_WhenCalled_ShouldUseRepositoryAndUnitOfWork()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        
        // Dummy object - passed but never used in this specific test
        var dummyLogger = new Mock<ILogger<Service<Product>>>();
        
        var service = new Service<Product>(mockRepository.Object, mockUnitOfWork.Object);
        
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = service.AddAsync(product).Result;

        // Assert
        Assert.NotNull(result);
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(), Times.Once);
    }

    [Fact]
    public void GetByIdAsync_WithDummyDependencies_ShouldReturnProduct()
    {
        // Arrange
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Dummy - UnitOfWork is not used in GetByIdAsync, but required by constructor
        var dummyUnitOfWork = new Mock<IUnitOfWork>();
        
        var expectedProduct = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 5,
            Price = 50
        };

        mockRepository.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(expectedProduct);

        var service = new Service<Product>(mockRepository.Object, dummyUnitOfWork.Object);

        // Act
        var result = service.GetByIdAsync(1).Result;

        // Assert
        Assert.Equal(expectedProduct.Id, result.Id);
        Assert.Equal(expectedProduct.Name, result.Name);
        
        // Verify dummy was never called
        dummyUnitOfWork.Verify(x => x.CommitAsync(), Times.Never);
        dummyUnitOfWork.Verify(x => x.Commit(), Times.Never);
    }
}
