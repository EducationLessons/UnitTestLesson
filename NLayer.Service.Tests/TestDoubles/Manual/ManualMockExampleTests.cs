using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;
using System.Linq.Expressions;

namespace NLayer.Service.Tests;

/// <summary>
/// Manual Mock Example (Without Moq):
/// A mock manually implemented with strict expectations and verification.
/// Mocks define expected behavior upfront and fail if expectations aren't met.
/// Unlike spies (which record what happened), mocks verify expectations were fulfilled.
/// </summary>
public class ManualMockExampleTests
{
    // Manual Mock Implementation - Has expectations and verifies them
    private class ProductRepositoryMock : IGenericRepository<Product>
    {
        // Expectations
        private readonly bool _strictMode;
        private readonly Dictionary<string, ExpectedCall> _expectations = new();
        private readonly List<string> _actualCalls = new();

        // Verification flags
        private bool _wasVerified = false;

        public ProductRepositoryMock(bool strictMode = true)
        {
            _strictMode = strictMode;
        }

        // Define expectations
        public void ExpectAddAsync(Product expectedProduct, int expectedTimes = 1)
        {
            _expectations["AddAsync"] = new ExpectedCall
            {
                MethodName = "AddAsync",
                ExpectedTimes = expectedTimes,
                ExpectedParameter = expectedProduct
            };
        }

        public void ExpectUpdate(Product expectedProduct, int expectedTimes = 1)
        {
            _expectations["Update"] = new ExpectedCall
            {
                MethodName = "Update",
                ExpectedTimes = expectedTimes,
                ExpectedParameter = expectedProduct
            };
        }

        public void ExpectRemove(Product expectedProduct, int expectedTimes = 1)
        {
            _expectations["Remove"] = new ExpectedCall
            {
                MethodName = "Remove",
                ExpectedTimes = expectedTimes,
                ExpectedParameter = expectedProduct
            };
        }

        public void ExpectGetByIdAsync(int id, Product returnValue, int expectedTimes = 1)
        {
            _expectations["GetByIdAsync"] = new ExpectedCall
            {
                MethodName = "GetByIdAsync",
                ExpectedTimes = expectedTimes,
                ExpectedParameter = id,
                ReturnValue = returnValue
            };
        }

        // Verify all expectations were met
        public void Verify()
        {
            _wasVerified = true;
            foreach (var expectation in _expectations.Values)
            {
                var actualCount = _actualCalls.Count(c => c.StartsWith(expectation.MethodName));

                if (actualCount != expectation.ExpectedTimes)
                {
                    throw new MockVerificationException(
                        $"Expected {expectation.MethodName} to be called {expectation.ExpectedTimes} time(s), but was called {actualCount} time(s)");
                }
            }
        }

        // Implementation
        public Task AddAsync(Product entity)
        {
            var callInfo = $"AddAsync({entity.Id})";
            _actualCalls.Add(callInfo);

            if (_expectations.TryGetValue("AddAsync", out var expectation))
            {
                var expected = expectation.ExpectedParameter as Product;
                if (_strictMode && expected != null && expected.Id != entity.Id)
                {
                    throw new MockVerificationException(
                        $"Expected AddAsync with Product.Id={expected.Id}, but got Product.Id={entity.Id}");
                }
            }
            else if (_strictMode)
            {
                throw new MockVerificationException($"Unexpected call to AddAsync");
            }

            return Task.CompletedTask;
        }

        public void Update(Product entity)
        {
            var callInfo = $"Update({entity.Id})";
            _actualCalls.Add(callInfo);

            if (_expectations.TryGetValue("Update", out var expectation))
            {
                var expected = expectation.ExpectedParameter as Product;
                if (_strictMode && expected != null && expected.Id != entity.Id)
                {
                    throw new MockVerificationException(
                        $"Expected Update with Product.Id={expected.Id}, but got Product.Id={entity.Id}");
                }
            }
            else if (_strictMode)
            {
                throw new MockVerificationException($"Unexpected call to Update");
            }
        }

        public void Remove(Product entity)
        {
            var callInfo = $"Remove({entity.Id})";
            _actualCalls.Add(callInfo);

            if (_expectations.TryGetValue("Remove", out var expectation))
            {
                var expected = expectation.ExpectedParameter as Product;
                if (_strictMode && expected != null && expected.Id != entity.Id)
                {
                    throw new MockVerificationException(
                        $"Expected Remove with Product.Id={expected.Id}, but got Product.Id={entity.Id}");
                }
            }
            else if (_strictMode)
            {
                throw new MockVerificationException($"Unexpected call to Remove");
            }
        }

        public Task<Product> GetByIdAsync(int id)
        {
            var callInfo = $"GetByIdAsync({id})";
            _actualCalls.Add(callInfo);

            if (_expectations.TryGetValue("GetByIdAsync", out var expectation))
            {
                if (_strictMode && (int)expectation.ExpectedParameter != id)
                {
                    throw new MockVerificationException(
                        $"Expected GetByIdAsync with id={expectation.ExpectedParameter}, but got id={id}");
                }
                return Task.FromResult((Product)expectation.ReturnValue);
            }
            else if (_strictMode)
            {
                throw new MockVerificationException($"Unexpected call to GetByIdAsync");
            }

            return Task.FromResult<Product>(null);
        }

        // Other methods throw in strict mode if called unexpectedly
        public IQueryable<Product> GetAll()
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to GetAll");
            return new List<Product>().AsQueryable();
        }

        public IQueryable<Product> Where(Expression<Func<Product, bool>> expression)
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to Where");
            return new List<Product>().AsQueryable();
        }

        public Task<bool> AnyAsync(Expression<Func<Product, bool>> expression)
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to AnyAsync");
            return Task.FromResult(false);
        }

        public Task AddRangeAsync(IEnumerable<Product> entities)
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to AddRangeAsync");
            return Task.CompletedTask;
        }

        public void RemoveRange(IEnumerable<Product> entities)
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to RemoveRange");
        }

        // Helper class
        private class ExpectedCall
        {
            public string MethodName { get; set; }
            public int ExpectedTimes { get; set; }
            public object ExpectedParameter { get; set; }
            public object ReturnValue { get; set; }
        }
    }

    // Manual Mock for UnitOfWork
    private class UnitOfWorkMock : IUnitOfWork
    {
        private int _expectedCommitAsyncTimes;
        private int _actualCommitAsyncCalls;
        private readonly bool _strictMode;

        public UnitOfWorkMock(bool strictMode = true)
        {
            _strictMode = strictMode;
        }

        public void ExpectCommitAsync(int times = 1)
        {
            _expectedCommitAsyncTimes = times;
        }

        public void Verify()
        {
            if (_actualCommitAsyncCalls != _expectedCommitAsyncTimes)
            {
                throw new MockVerificationException(
                    $"Expected CommitAsync to be called {_expectedCommitAsyncTimes} time(s), but was called {_actualCommitAsyncCalls} time(s)");
            }
        }

        public Task CommitAsync()
        {
            _actualCommitAsyncCalls++;
            return Task.CompletedTask;
        }

        public void Commit()
        {
            if (_strictMode) throw new MockVerificationException("Unexpected call to Commit");
        }
    }

    // Custom exception for mock verification failures
    public class MockVerificationException : Exception
    {
        public MockVerificationException(string message) : base(message) { }
    }

    [Fact]
    public void AddAsync_WithManualMock_ShouldMeetExpectations()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 100
        };

        // Set expectations - Mock knows what to expect
        mockRepository.ExpectAddAsync(product, expectedTimes: 1);
        mockUnitOfWork.ExpectCommitAsync(times: 1);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act
        service.AddAsync(product).Wait();

        // Assert - Verify expectations were met
        mockRepository.Verify();
        mockUnitOfWork.Verify();
    }

    [Fact]
    public void AddAsync_WithWrongProduct_ShouldFailMockVerification()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var expectedProduct = new Product { Id = 1, Name = "Expected", Stock = 10, Price = 100 };
        var actualProduct = new Product { Id = 2, Name = "Actual", Stock = 20, Price = 200 };

        // Mock expects product with Id=1
        mockRepository.ExpectAddAsync(expectedProduct, expectedTimes: 1);
        mockUnitOfWork.ExpectCommitAsync(times: 1);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act & Assert - Mock throws because wrong product was used
        var exception = Assert.Throws<AggregateException>(() => service.AddAsync(actualProduct).Wait());
        Assert.IsType<MockVerificationException>(exception.InnerException);
        Assert.Contains("Expected AddAsync with Product.Id=1, but got Product.Id=2", exception.InnerException.Message);
    }

    [Fact]
    public void UpdateAsync_WithManualMock_ShouldVerifyExactProduct()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var product = new Product
        {
            Id = 10,
            Name = "Updated Product",
            Stock = 20,
            Price = 200
        };

        // Set expectations
        mockRepository.ExpectUpdate(product, expectedTimes: 1);
        mockUnitOfWork.ExpectCommitAsync(times: 1);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act
        service.UpdateAsync(product).Wait();

        // Assert - Mock verifies exact expectations
        mockRepository.Verify();
        mockUnitOfWork.Verify();
    }

    [Fact]
    public void RemoveAsync_WithManualMock_ShouldVerifyCorrectProduct()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var product = new Product
        {
            Id = 5,
            Name = "Product to Remove",
            Stock = 1,
            Price = 10
        };

        // Set expectations
        mockRepository.ExpectRemove(product, expectedTimes: 1);
        mockUnitOfWork.ExpectCommitAsync(times: 1);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act
        service.RemoveAsync(product).Wait();

        // Assert - Mock verifies expectations
        mockRepository.Verify();
        mockUnitOfWork.Verify();
    }

    [Fact]
    public void GetByIdAsync_WithManualMock_ShouldReturnExpectedProduct()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var expectedProduct = new Product
        {
            Id = 42,
            Name = "Expected Product",
            Stock = 100,
            Price = 1000
        };

        // Set expectations - Mock knows what to return
        mockRepository.ExpectGetByIdAsync(id: 42, returnValue: expectedProduct, expectedTimes: 1);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act
        var result = service.GetByIdAsync(42).Result;

        // Assert
        Assert.Equal(expectedProduct.Id, result.Id);
        Assert.Equal(expectedProduct.Name, result.Name);

        // Verify expectations
        mockRepository.Verify();
    }

    [Fact]
    public void UnexpectedMethodCall_InStrictMode_ShouldThrowException()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var product = new Product { Id = 1, Name = "Test", Stock = 10, Price = 100 };

        // No expectations set - all calls are unexpected

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act & Assert - Mock throws on unexpected call
        var exception = Assert.Throws<AggregateException>(() => service.AddAsync(product).Wait());
        Assert.IsType<MockVerificationException>(exception.InnerException);
        Assert.Contains("Unexpected call to AddAsync", exception.InnerException.Message);
    }

    [Fact]
    public void CalledFewerTimes_ShouldFailVerification()
    {
        // Arrange
        var mockRepository = new ProductRepositoryMock(strictMode: true);
        var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);

        var product = new Product { Id = 1, Name = "Test", Stock = 10, Price = 100 };

        // Expect 2 calls
        mockRepository.ExpectAddAsync(product, expectedTimes: 2);
        mockUnitOfWork.ExpectCommitAsync(times: 2);

        var service = new Service<Product>(mockRepository, mockUnitOfWork);

        // Act - Only call once
        service.AddAsync(product).Wait();

        // Assert - Verification fails because not called enough times
        var exception = Assert.Throws<MockVerificationException>(() => mockRepository.Verify());
        Assert.Contains("Expected AddAsync to be called 2 time(s), but was called 1 time(s)", exception.Message);
    }
}
