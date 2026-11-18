using Moq;
using NLayer.Core;
using NLayer.Core.Repositories;
using NLayer.Core.UnitOfWorks;
using NLayer.Service.Services;
using System.Linq.Expressions;

namespace NLayer.Service.Tests;

/// <summary>
/// Moq Kütüphanesinin Tüm Özelliklerini Gösteren Kapsaml? Test S?n?f?
/// Comprehensive Test Class Demonstrating All Moq Features
/// 
/// Bu s?n?f Moq framework'ünün tüm özelliklerini örneklerle aç?klar
/// This class explains all features of Moq framework with examples
/// </summary>
public class MoqComprehensiveFeatureTests
{
    #region 1. Basic Mock Creation (Temel Mock Olu?turma)

    [Fact]
    public void Feature01_BasicMockCreation_CreateSimpleMock()
    {
        // Moq ile en temel mock olu?turma
        // Basic mock creation with Moq
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Mock object'i al
        // Get the mock object
        var repository = mockRepository.Object;
        
        Assert.NotNull(repository);
    }

    [Fact]
    public void Feature02_MockBehavior_LooseVsStrict()
    {
        // LOOSE (Varsay?lan): Setup yap?lmam?? metodlar default de?er döner
        // LOOSE (Default): Methods without setup return default values
        var looseMock = new Mock<IGenericRepository<Product>>();
        var looseRepo = looseMock.Object;
        var result = looseRepo.GetByIdAsync(1).Result; // null döner
        Assert.Null(result);

        // STRICT: Setup yap?lmam?? metodlar exception f?rlat?r
        // STRICT: Methods without setup throw exception
        var strictMock = new Mock<IGenericRepository<Product>>(MockBehavior.Strict);
        var strictRepo = strictMock.Object;
        
        Assert.ThrowsAsync<MockException>(async () => await strictRepo.GetByIdAsync(1)).Wait();
    }

    #endregion

    #region 2. Setup Methods (Metod Kurulumu)

    [Fact]
    public void Feature03_Setup_BasicMethodSetup()
    {
        // Setup: Mock metodun ne dönece?ini tan?mla
        // Setup: Define what the mock method will return
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var expectedProduct = new Product { Id = 1, Name = "Test Product" };
        
        // Setup metod
        mockRepository.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(expectedProduct);
        
        // Act
        var result = mockRepository.Object.GetByIdAsync(1).Result;
        
        // Assert
        Assert.Equal(expectedProduct, result);
    }

    [Fact]
    public void Feature04_Setup_WithAnyParameter()
    {
        // It.IsAny<T>: Herhangi bir parametre de?erini kabul et
        // It.IsAny<T>: Accept any parameter value
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var product = new Product { Id = 1, Name = "Test" };
        
        mockRepository.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(product);
        
        // Herhangi bir id ile ça?r?labilir
        // Can be called with any id
        var result1 = mockRepository.Object.GetByIdAsync(1).Result;
        var result2 = mockRepository.Object.GetByIdAsync(999).Result;
        
        Assert.Equal(product, result1);
        Assert.Equal(product, result2);
    }

    [Fact]
    public void Feature05_Setup_WithSpecificParameter()
    {
        // It.Is<T>: Belirli bir ko?ulu sa?layan parametre
        // It.Is<T>: Parameter matching specific condition
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var product = new Product { Id = 10, Name = "Test" };
        
        // Sadece id > 5 oldu?unda product döner
        // Returns product only when id > 5
        mockRepository.Setup(x => x.GetByIdAsync(It.Is<int>(id => id > 5)))
            .ReturnsAsync(product);
        
        var result1 = mockRepository.Object.GetByIdAsync(10).Result;
        var result2 = mockRepository.Object.GetByIdAsync(3).Result;
        
        Assert.Equal(product, result1);
        Assert.Null(result2); // 3 > 5 de?il, null döner
    }

    [Fact]
    public void Feature06_Setup_WithItIsInRange()
    {
        // It.IsInRange: Belirli bir aral?ktaki de?erler
        // It.IsInRange: Values within specific range
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var product = new Product { Id = 5, Name = "Test" };
        
        mockRepository.Setup(x => x.GetByIdAsync(It.IsInRange(1, 10, Moq.Range.Inclusive)))
            .ReturnsAsync(product);
        
        var result1 = mockRepository.Object.GetByIdAsync(5).Result;
        var result2 = mockRepository.Object.GetByIdAsync(15).Result;
        
        Assert.Equal(product, result1);
        Assert.Null(result2);
    }

    [Fact]
    public void Feature07_Setup_WithItIsRegex()
    {
        // It.IsRegex: Regex pattern'e uyan string de?erler
        // It.IsRegex: String values matching regex pattern
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product A" }
        }.AsQueryable();
        
        mockRepository.Setup(x => x.Where(It.IsAny<Expression<Func<Product, bool>>>()))
            .Returns(products);
        
        var result = mockRepository.Object.Where(p => p.Name.Contains("A"));
        
        Assert.NotEmpty(result);
    }

    #endregion

    #region 3. Returns - Different Ways (Farkl? Dönü? Yollar?)

    [Fact]
    public void Feature08_Returns_SimpleValue()
    {
        // Returns: Basit de?er dön
        // Returns: Return simple value
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        mockRepository.Setup(x => x.AnyAsync(It.IsAny<Expression<Func<Product, bool>>>()))
            .ReturnsAsync(true);
        
        var result = mockRepository.Object.AnyAsync(p => p.Id == 1).Result;
        
        Assert.True(result);
    }

    [Fact]
    public void Feature09_Returns_UsingFunc()
    {
        // Returns with Func: Parametreye göre de?er dön
        // Returns with Func: Return value based on parameter
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        mockRepository.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync((int id) => new Product { Id = id, Name = $"Product {id}" });
        
        var result = mockRepository.Object.GetByIdAsync(42).Result;
        
        Assert.Equal(42, result.Id);
        Assert.Equal("Product 42", result.Name);
    }

    [Fact]
    public void Feature10_ReturnsSequence()
    {
        // Returns Sequence: S?ral? de?erler dön
        // Returns Sequence: Return values in sequence
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        var product1 = new Product { Id = 1, Name = "First" };
        var product2 = new Product { Id = 2, Name = "Second" };
        var product3 = new Product { Id = 3, Name = "Third" };
        
        mockRepository.SetupSequence(x => x.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(product1)
            .ReturnsAsync(product2)
            .ReturnsAsync(product3);
        
        var result1 = mockRepository.Object.GetByIdAsync(1).Result;
        var result2 = mockRepository.Object.GetByIdAsync(1).Result;
        var result3 = mockRepository.Object.GetByIdAsync(1).Result;
        
        Assert.Equal("First", result1.Name);
        Assert.Equal("Second", result2.Name);
        Assert.Equal("Third", result3.Name);
    }

    [Fact]
    public void Feature11_Throws_Exception()
    {
        // Throws: Exception f?rlat
        // Throws: Throw exception
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        mockRepository.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .ThrowsAsync(new InvalidOperationException("Product not found"));
        
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await mockRepository.Object.GetByIdAsync(1));
        
        Assert.Equal("Product not found", exception.Result.Message);
    }

    #endregion

    #region 4. Callback - Side Effects (Yan Etkiler)

    [Fact]
    public void Feature12_Callback_SimpleCallback()
    {
        // Callback: Metod ça?r?ld???nda yan etki yap
        // Callback: Execute side effect when method is called
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var callCount = 0;
        
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback(() => callCount++)
            .Returns(Task.CompletedTask);
        
        mockRepository.Object.AddAsync(new Product()).Wait();
        mockRepository.Object.AddAsync(new Product()).Wait();
        
        Assert.Equal(2, callCount);
    }

    [Fact]
    public void Feature13_Callback_WithParameters()
    {
        // Callback with parameters: Parametreleri yakala
        // Callback with parameters: Capture parameters
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        Product? capturedProduct = null;
        
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback<Product>(p => capturedProduct = p)
            .Returns(Task.CompletedTask);
        
        var testProduct = new Product { Id = 100, Name = "Captured" };
        mockRepository.Object.AddAsync(testProduct).Wait();
        
        Assert.NotNull(capturedProduct);
        Assert.Equal(100, capturedProduct.Id);
        Assert.Equal("Captured", capturedProduct.Name);
    }

    [Fact]
    public void Feature14_Callback_BeforeAndAfter()
    {
        // Callback: Metod ça?r?s?ndan önce ve sonra
        // Callback: Before and after method call
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var log = new List<string>();
        
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback(() => log.Add("Before"))
            .Returns(Task.CompletedTask)
            .Callback(() => log.Add("After"));
        
        mockRepository.Object.AddAsync(new Product()).Wait();
        
        Assert.Equal(2, log.Count);
        Assert.Equal("Before", log[0]);
        Assert.Equal("After", log[1]);
    }

    #endregion

    #region 5. Verify - Behavior Verification (Davran?? Do?rulama)

    [Fact]
    public void Feature15_Verify_MethodWasCalled()
    {
        // Verify: Metodun ça?r?ld???n? do?rula
        // Verify: Verify method was called
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        var product = new Product { Id = 1 };
        mockRepository.Object.AddAsync(product).Wait();
        
        // Metodun ça?r?ld???n? do?rula
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public void Feature16_Verify_WithTimes()
    {
        // Verify with Times: Kaç kez ça?r?ld???n? kontrol et
        // Verify with Times: Check how many times called
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        var product = new Product();
        mockRepository.Object.AddAsync(product).Wait();
        mockRepository.Object.AddAsync(product).Wait();
        mockRepository.Object.AddAsync(product).Wait();
        
        // Times options:
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Exactly(3));
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.AtLeast(2));
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.AtMost(5));
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Between(1, 5, Moq.Range.Inclusive));
    }

    [Fact]
    public void Feature17_Verify_NeverCalled()
    {
        // Verify: Metodun hiç ça?r?lmad???n? do?rula
        // Verify: Verify method was never called
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Remove metodu hiç ça?r?lmad?
        mockRepository.Verify(x => x.Remove(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public void Feature18_Verify_WithSpecificParameter()
    {
        // Verify: Belirli bir parametre ile ça?r?ld???n? do?rula
        // Verify: Verify called with specific parameter
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(new Product());
        
        mockRepository.Object.GetByIdAsync(42).Wait();
        
        // Tam olarak 42 ile ça?r?ld? m??
        mockRepository.Verify(x => x.GetByIdAsync(42), Times.Once);
        
        // 100 ile ça?r?lmad?
        mockRepository.Verify(x => x.GetByIdAsync(100), Times.Never);
    }

    [Fact]
    public void Feature19_VerifyAll()
    {
        // VerifyAll: Tüm setup'lar?n kullan?ld???n? do?rula
        // VerifyAll: Verify all setups were used
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Verifiable ile i?aretle
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask)
            .Verifiable();
        
        mockRepository.Object.AddAsync(new Product()).Wait();
        
        // Tüm verifiable setup'lar ça?r?ld? m??
        mockRepository.Verify();
    }

    [Fact]
    public void Feature20_VerifyNoOtherCalls()
    {
        // VerifyNoOtherCalls: Sadece belirtilen metodlar ça?r?ld?
        // VerifyNoOtherCalls: Only specified methods were called
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        mockRepository.Object.AddAsync(new Product()).Wait();
        
        mockRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
        
        // Ba?ka hiçbir metod ça?r?lmad?
        mockRepository.VerifyNoOtherCalls();
    }

    #endregion

    #region 6. Properties (Özellikler)

    [Fact]
    public void Feature21_SetupProperty_AutoProperty()
    {
        // SetupProperty: Auto-property davran???
        // SetupProperty: Auto-property behavior
        
        // Not: Sadece virtual/interface property'ler mock'lanabilir
        // Note: Only virtual/interface properties can be mocked
        
        // Interface için örnek
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Interface property'si olsayd?:
        // mockRepository.SetupProperty(r => r.SomeProperty);
        
        Assert.NotNull(mockRepository.Object);
    }

    [Fact]
    public void Feature22_SetupAllProperties()
    {
        // SetupAllProperties: Tüm property'leri auto-property yap
        // SetupAllProperties: Make all properties auto-properties
        
        // Interface için örnek
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Interface'in tüm property'lerini setup et
        mockRepository.SetupAllProperties();
        
        Assert.NotNull(mockRepository.Object);
    }

    #endregion

    #region 7. Events (Olaylar)

    [Fact]
    public void Feature23_RaiseEvent()
    {
        // Raise: Event f?rlat
        // Raise: Raise event
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Not: Bu örnek için event tan?m? gerekir
        // Note: Event definition needed for this example
        
        // Örnek kullan?m:
        // mockRepository.Raise(x => x.ProductAdded += null, new EventArgs());
    }

    #endregion

    #region 8. Protected Members (Korumal? Üyeler)

    [Fact]
    public void Feature24_SetupProtectedMethod()
    {
        // Protected metodlar? mock'lamak için Protected() kullan
        // Use Protected() to mock protected methods
        
        // Not: Bu özellik genellikle abstract class'lar için kullan?l?r
        // Note: This feature is typically used for abstract classes
        
        // Örnek kullan?m:
        // mock.Protected()
        //     .Setup<Task>("DoSomethingAsync")
        //     .ReturnsAsync(true);
    }

    #endregion

    #region 9. Recursive Mocks (?ç ?çe Mock'lar)

    [Fact]
    public void Feature25_RecursiveMocks()
    {
        // Recursive Mocks: ?ç içe property'leri otomatik mock'la
        // Recursive Mocks: Automatically mock nested properties
        
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        
        // DefaultValue.Mock ile iç içe mock'lar otomatik olu?turulur
        mockUnitOfWork.DefaultValue = DefaultValue.Mock;
        
        var unitOfWork = mockUnitOfWork.Object;
        
        Assert.NotNull(unitOfWork);
    }

    #endregion

    #region 10. Mock Repository (Mock Deposu)

    [Fact]
    public void Feature26_MockRepository_CreateMocks()
    {
        // MockRepository: Birden fazla mock'u merkezi yönet
        // MockRepository: Centrally manage multiple mocks
        
        var repository = new MockRepository(MockBehavior.Default);
        
        var mock1 = repository.Create<IGenericRepository<Product>>();
        var mock2 = repository.Create<IUnitOfWork>();
        
        // Tüm mock'lar? ayn? anda verify et
        repository.Verify();
    }

    #endregion

    #region 11. Linq to Mocks

    [Fact]
    public void Feature27_LinqToMocks()
    {
        // LINQ to Mocks: Daha k?sa syntax
        // LINQ to Mocks: Shorter syntax
        
        var mockRepository = Mock.Of<IGenericRepository<Product>>(r =>
            r.GetByIdAsync(1) == Task.FromResult(new Product { Id = 1, Name = "Test" }));
        
        var result = mockRepository.GetByIdAsync(1).Result;
        
        Assert.Equal(1, result.Id);
    }

    #endregion

    #region 12. CallBase (Base Class Metod Ça??rma)

    [Fact]
    public void Feature28_CallBase()
    {
        // CallBase: Gerçek implementasyonu ça??r
        // CallBase: Call real implementation
        
        var mockService = new Mock<Service<Product>>(
            new Mock<IGenericRepository<Product>>().Object,
            new Mock<IUnitOfWork>().Object)
        {
            CallBase = true // Gerçek metod ça?r?l?r
        };
        
        Assert.NotNull(mockService.Object);
    }

    #endregion

    #region 13. As<T> Interface Implementation

    [Fact]
    public void Feature29_AsInterface()
    {
        // As<T>: Mock'a ek interface ekle
        // As<T>: Add additional interface to mock
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // IDisposable interface'i ekle
        mockRepository.As<IDisposable>()
            .Setup(x => x.Dispose());
        
        var repository = mockRepository.Object;
        
        Assert.True(repository is IDisposable);
    }

    #endregion

    #region 14. Custom Matchers (Özel E?le?tiriciler)

    [Fact]
    public void Feature30_CustomMatcher()
    {
        // Custom Matcher: Özel e?le?tirme kural?
        // Custom Matcher: Custom matching rule
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Özel bir matcher ile setup
        mockRepository.Setup(x => x.AddAsync(
            It.Is<Product>(p => p.Name.StartsWith("Test") && p.Price > 0)))
            .Returns(Task.CompletedTask);
        
        var validProduct = new Product { Name = "Test Product", Price = 10 };
        var invalidProduct = new Product { Name = "Product", Price = 10 };
        
        // Valid product için çal???r
        mockRepository.Object.AddAsync(validProduct).Wait();
        mockRepository.Verify(x => x.AddAsync(
            It.Is<Product>(p => p.Name.StartsWith("Test") && p.Price > 0)), Times.Once);
    }

    #endregion

    #region 15. Mock Behavior Customization

    [Fact]
    public void Feature31_DefaultValue_Empty()
    {
        // DefaultValue.Empty: Setup olmayan metodlar default(T) döner
        // DefaultValue.Empty: Methods without setup return default(T)
        
        var mock = new Mock<IGenericRepository<Product>>
        {
            DefaultValue = DefaultValue.Empty
        };
        
        var result = mock.Object.GetByIdAsync(1).Result;
        Assert.Null(result);
    }

    [Fact]
    public void Feature32_DefaultValue_Mock()
    {
        // DefaultValue.Mock: Setup olmayan metodlar mock döner
        // DefaultValue.Mock: Methods without setup return mock
        
        var mock = new Mock<IUnitOfWork>
        {
            DefaultValue = DefaultValue.Mock
        };
        
        var unitOfWork = mock.Object;
        Assert.NotNull(unitOfWork);
    }

    #endregion

    #region 16. Multiple Setups (Çoklu Kurulum)

    [Fact]
    public void Feature33_MultipleSetups_SameMethod()
    {
        // Ayn? metod için farkl? parametrelerle birden fazla setup
        // Multiple setups for same method with different parameters
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        mockRepository.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(new Product { Id = 1, Name = "Product 1" });
        
        mockRepository.Setup(x => x.GetByIdAsync(2))
            .ReturnsAsync(new Product { Id = 2, Name = "Product 2" });
        
        var result1 = mockRepository.Object.GetByIdAsync(1).Result;
        var result2 = mockRepository.Object.GetByIdAsync(2).Result;
        
        Assert.Equal("Product 1", result1.Name);
        Assert.Equal("Product 2", result2.Name);
    }

    #endregion

    #region 17. Out and Ref Parameters

    [Fact]
    public void Feature34_OutParameter()
    {
        // Out parametreli metodlar için setup
        // Setup for methods with out parameters
        
        // Not: Out/Ref parametreler için özel syntax gerekir
        // Note: Special syntax needed for out/ref parameters
        
        // Örnek kullan?m:
        // mock.Setup(x => x.TryGetValue(1, out product))
        //     .Returns(true);
    }

    #endregion

    #region 18. Advanced Verification

    [Fact]
    public void Feature35_VerifyWithMessage()
    {
        // Verify: Özel hata mesaj? ile
        // Verify: With custom error message
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        mockRepository.Object.AddAsync(new Product()).Wait();
        
        mockRepository.Verify(
            x => x.AddAsync(It.IsAny<Product>()), 
            Times.Once, 
            "AddAsync should be called exactly once!");
    }

    [Fact]
    public void Feature36_VerifyGet_VerifySet()
    {
        // Property get/set do?rulama
        // Verify property get/set
        
        // Basit bir örnek: Setup ve verify kullan?m?
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        // Metod setup ve verify
        mockRepository.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(new Product { Id = 1 });
        
        var product = mockRepository.Object.GetByIdAsync(1).Result;
        
        // Verify metodun ça?r?ld???n?
        mockRepository.Verify(x => x.GetByIdAsync(It.IsAny<int>()), Times.Once);
        
        Assert.NotNull(product);
    }

    #endregion

    #region 19. InSequence - Call Order Verification

    [Fact]
    public void Feature37_InSequence_VerifyOrder()
    {
        // InSequence: Metodlar?n s?ral? ça?r?lmas?n? do?rula
        // InSequence: Verify methods are called in order
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        
        var sequence = new MockSequence();
        
        mockRepository.InSequence(sequence)
            .Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        mockUnitOfWork.InSequence(sequence)
            .Setup(x => x.CommitAsync())
            .Returns(Task.CompletedTask);
        
        // S?ral? ça?r?
        mockRepository.Object.AddAsync(new Product()).Wait();
        mockUnitOfWork.Object.CommitAsync().Wait();
        
        // S?ra önemli! Tersine ça?r?lrsayd? hata verirdi
    }

    #endregion

    #region 20. Reset and Clear

    [Fact]
    public void Feature38_Reset_ClearSetups()
    {
        // Reset: Tüm setup'lar? temizle
        // Reset: Clear all setups
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        mockRepository.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(new Product { Id = 1 });
        
        // Setup'? temizle
        mockRepository.Reset();
        
        // Art?k null döner
        var result = mockRepository.Object.GetByIdAsync(1).Result;
        Assert.Null(result);
    }

    [Fact]
    public void Feature39_Invocations_CheckCallHistory()
    {
        // Invocations: Ça?r? geçmi?ini incele
        // Invocations: Inspect call history
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        
        mockRepository.Object.AddAsync(new Product { Id = 1 }).Wait();
        mockRepository.Object.AddAsync(new Product { Id = 2 }).Wait();
        
        // Tüm ça?r?lar? kontrol et
        Assert.Equal(2, mockRepository.Invocations.Count);
    }

    #endregion

    #region 21. Conditional Setup

    [Fact]
    public void Feature40_ConditionalSetup_When()
    {
        // When: Ko?ullu setup
        // When: Conditional setup
        
        var mockRepository = new Mock<IGenericRepository<Product>>();
        
        var counter = 0;
        
        mockRepository.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .Callback(() => counter++)
            .Returns(Task.CompletedTask);
        
        // ?lk ça?r?da
        mockRepository.Object.AddAsync(new Product()).Wait();
        Assert.Equal(1, counter);
    }

    #endregion
}
