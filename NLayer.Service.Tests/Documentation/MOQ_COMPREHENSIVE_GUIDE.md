# Moq Kütüphanesi - Kapsaml? Rehber

Bu döküman, Moq kütüphanesinin tüm özelliklerini detayl? örneklerle aç?klar.

## ?? ?çindekiler

1. [Moq Nedir?](#moq-nedir)
2. [Temel Kavramlar](#temel-kavramlar)
3. [Mock Olu?turma](#mock-olu?turma)
4. [Setup Metodlar?](#setup-metodlar?)
5. [Returns - Dönü? De?erleri](#returns---dönü?-de?erleri)
6. [Callback - Yan Etkiler](#callback---yan-etkiler)
7. [Verify - Do?rulama](#verify---do?rulama)
8. [Property ??lemleri](#property-i??lemleri)
9. [?leri Seviye Özellikler](#i?leri-seviye-özellikler)
10. [Best Practices](#best-practices)

---

## Moq Nedir?

**Moq** (Mock You), .NET için en popüler mocking framework'üdür. Unit testlerde ba??ml?l?klar? simüle etmek (mock'lamak) için kullan?l?r.

### Temel Avantajlar?

? **Basit Syntax**: Lambda expression'lar ile kolay kullan?m
? **Type-Safe**: Compile-time type checking
? **IntelliSense Deste?i**: IDE'de otomatik tamamlama
? **NuGet**: Kolay kurulum
? **Linq to Mocks**: Daha k?sa kod yazma

### Kurulum

```bash
dotnet add package Moq
```

---

## Temel Kavramlar

### Mock Nedir?

Mock, gerçek bir nesnenin test için olu?turulmu? sahte versiyonudur.

```csharp
// Gerçek nesne yerine mock kullan
var mockRepository = new Mock<IProductRepository>();
var repository = mockRepository.Object; // Mock nesnesini al
```

### Mock Behavior (Davran?? Modlar?)

#### 1. Loose (Varsay?lan)
```csharp
var mock = new Mock<IRepository>(); // Default: Loose
// Setup yap?lmayan metodlar default de?er döner (null, 0, false vb.)
```

#### 2. Strict (Kat?)
```csharp
var mock = new Mock<IRepository>(MockBehavior.Strict);
// Setup yap?lmayan metodlar MockException f?rlat?r
```

**Ne zaman hangisi?**
- **Loose**: Ço?u durumda, esnek testler için
- **Strict**: Tüm ça?r?lar?n kontrol edilmesi gerekti?inde

---

## Mock Olu?turma

### 1. Basit Mock

```csharp
[Fact]
public void CreateSimpleMock()
{
    // Interface için mock olu?tur
    var mockRepository = new Mock<IGenericRepository<Product>>();
    
    // Mock nesnesini al
    var repository = mockRepository.Object;
    
    Assert.NotNull(repository);
}
```

### 2. Constructor Parametreleri ile Mock

```csharp
[Fact]
public void CreateMockWithConstructorParams()
{
    var mockLogger = new Mock<ILogger>();
    var mockMapper = new Mock<IMapper>();
    
    // Service mock'u constructor parametreleri ile
    var mockService = new Mock<Service<Product>>(
        mockLogger.Object,
        mockMapper.Object
    );
}
```

### 3. Birden Fazla Interface

```csharp
[Fact]
public void MockMultipleInterfaces()
{
    var mock = new Mock<IRepository>();
    
    // Ek interface ekle
    mock.As<IDisposable>()
        .Setup(x => x.Dispose());
    
    var obj = mock.Object;
    Assert.True(obj is IDisposable);
}
```

---

## Setup Metodlar?

Setup, mock metodun nas?l davranaca??n? tan?mlar.

### 1. Temel Setup

```csharp
[Fact]
public void BasicSetup()
{
    var mock = new Mock<IRepository>();
    
    // GetByIdAsync her zaman ayn? product'? dönsün
    mock.Setup(x => x.GetByIdAsync(1))
        .ReturnsAsync(new Product { Id = 1, Name = "Test" });
    
    var result = mock.Object.GetByIdAsync(1).Result;
    Assert.Equal("Test", result.Name);
}
```

### 2. It.IsAny<T> - Herhangi Bir De?er

```csharp
[Fact]
public void SetupWithIsAny()
{
    var mock = new Mock<IRepository>();
    
    // Herhangi bir int de?eri ile ça?r?labilir
    mock.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
        .ReturnsAsync(new Product { Name = "Any Product" });
    
    var result1 = mock.Object.GetByIdAsync(1).Result;
    var result2 = mock.Object.GetByIdAsync(999).Result;
    
    // ?kisi de ayn? sonucu döner
    Assert.Equal("Any Product", result1.Name);
    Assert.Equal("Any Product", result2.Name);
}
```

**Ne Zaman Kullan?l?r?**
- Parametre de?eri önemli de?ilse
- Tüm de?erler için ayn? davran?? isteniyorsa

### 3. It.Is<T> - Ko?ullu E?le?tirme

```csharp
[Fact]
public void SetupWithIs()
{
    var mock = new Mock<IRepository>();
    
    // Sadece id > 10 oldu?unda döner
    mock.Setup(x => x.GetByIdAsync(It.Is<int>(id => id > 10)))
        .ReturnsAsync(new Product { Name = "Big ID" });
    
    var result1 = mock.Object.GetByIdAsync(15).Result;  // OK
    var result2 = mock.Object.GetByIdAsync(5).Result;   // null
    
    Assert.NotNull(result1);
    Assert.Null(result2);
}
```

**Örnek Kullan?mlar:**
```csharp
// Pozitif say?lar için
It.Is<int>(x => x > 0)

// String içeriyor mu?
It.Is<string>(s => s.Contains("test"))

// Complex object kontrolü
It.Is<Product>(p => p.Price > 100 && p.Stock > 0)
```

### 4. It.IsInRange - Aral?k Kontrolü

```csharp
[Fact]
public void SetupWithIsInRange()
{
    var mock = new Mock<IRepository>();
    
    // 1-100 aras?ndaki de?erler için
    mock.Setup(x => x.GetByIdAsync(
        It.IsInRange(1, 100, Moq.Range.Inclusive)))
        .ReturnsAsync(new Product { Name = "In Range" });
    
    var result1 = mock.Object.GetByIdAsync(50).Result;   // OK
    var result2 = mock.Object.GetByIdAsync(150).Result;  // null
}
```

**Range Seçenekleri:**
- `Range.Inclusive`: 1-100 dahil
- `Range.Exclusive`: 1-100 hariç

### 5. It.IsRegex - Regex E?le?tirme

```csharp
[Fact]
public void SetupWithRegex()
{
    var mock = new Mock<IRepository>();
    
    // Email format?nda string için
    mock.Setup(x => x.FindByEmail(
        It.IsRegex(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$")))
        .Returns(new User());
    
    var result = mock.Object.FindByEmail("test@example.com");
    Assert.NotNull(result);
}
```

---

## Returns - Dönü? De?erleri

### 1. Basit De?er Dönme

```csharp
[Fact]
public void ReturnSimpleValue()
{
    var mock = new Mock<IRepository>();
    
    // Task<bool> dönen metod
    mock.Setup(x => x.ExistsAsync(It.IsAny<int>()))
        .ReturnsAsync(true);
    
    var result = mock.Object.ExistsAsync(1).Result;
    Assert.True(result);
}
```

### 2. Func ile Dinamik Dönü?

```csharp
[Fact]
public void ReturnWithFunc()
{
    var mock = new Mock<IRepository>();
    
    // Parametreye göre de?er dön
    mock.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
        .ReturnsAsync((int id) => 
            new Product { Id = id, Name = $"Product {id}" });
    
    var result = mock.Object.GetByIdAsync(42).Result;
    Assert.Equal(42, result.Id);
    Assert.Equal("Product 42", result.Name);
}
```

### 3. ReturnsAsync - Async Metodlar

```csharp
[Fact]
public void ReturnsAsync()
{
    var mock = new Mock<IRepository>();
    
    // Async metod için
    mock.Setup(x => x.GetByIdAsync(1))
        .ReturnsAsync(new Product { Id = 1 });
    
    // Ya da
    mock.Setup(x => x.GetByIdAsync(1))
        .Returns(Task.FromResult(new Product { Id = 1 }));
}
```

### 4. SetupSequence - S?ral? Dönü?ler

```csharp
[Fact]
public void ReturnSequence()
{
    var mock = new Mock<IRepository>();
    
    // Her ça?r?da farkl? de?er dön
    mock.SetupSequence(x => x.GetNextId())
        .Returns(1)
        .Returns(2)
        .Returns(3);
    
    Assert.Equal(1, mock.Object.GetNextId());
    Assert.Equal(2, mock.Object.GetNextId());
    Assert.Equal(3, mock.Object.GetNextId());
}
```

**Kullan?m Senaryolar?:**
- State de?i?imi simülasyonu
- Farkl? durumlar? test etme
- Retry mekanizmas? testi

### 5. Throws - Exception F?rlatma

```csharp
[Fact]
public void ThrowsException()
{
    var mock = new Mock<IRepository>();
    
    // Exception f?rlat
    mock.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
        .ThrowsAsync(new NotFoundException("Not found"));
    
    var exception = Assert.ThrowsAsync<NotFoundException>(
        async () => await mock.Object.GetByIdAsync(1));
    
    Assert.Equal("Not found", exception.Result.Message);
}
```

**Exception Türleri:**
```csharp
// Belirli exception
.Throws(new InvalidOperationException())
.ThrowsAsync(new NotFoundException())

// Generic exception
.Throws<ArgumentException>()
```

---

## Callback - Yan Etkiler

Callback, metod ça?r?ld???nda ek i?lemler yapman?z? sa?lar.

### 1. Basit Callback

```csharp
[Fact]
public void SimpleCallback()
{
    var mock = new Mock<IRepository>();
    var callCount = 0;
    
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Callback(() => callCount++)
        .Returns(Task.CompletedTask);
    
    mock.Object.AddAsync(new Product()).Wait();
    mock.Object.AddAsync(new Product()).Wait();
    
    Assert.Equal(2, callCount);
}
```

### 2. Parametreleri Yakalama

```csharp
[Fact]
public void CallbackWithParameters()
{
    var mock = new Mock<IRepository>();
    Product capturedProduct = null;
    
    // Parametreyi yakala
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Callback<Product>(p => capturedProduct = p)
        .Returns(Task.CompletedTask);
    
    var testProduct = new Product { Id = 100, Name = "Test" };
    mock.Object.AddAsync(testProduct).Wait();
    
    Assert.NotNull(capturedProduct);
    Assert.Equal(100, capturedProduct.Id);
}
```

### 3. Birden Fazla Callback

```csharp
[Fact]
public void MultipleCallbacks()
{
    var mock = new Mock<IRepository>();
    var log = new List<string>();
    
    mock.Setup(x => x.SaveAsync())
        .Callback(() => log.Add("Before Save"))
        .Returns(Task.CompletedTask)
        .Callback(() => log.Add("After Save"));
    
    mock.Object.SaveAsync().Wait();
    
    Assert.Equal(2, log.Count);
    Assert.Equal("Before Save", log[0]);
    Assert.Equal("After Save", log[1]);
}
```

**Kullan?m Alanlar?:**
- State de?i?ikli?i simülasyonu
- Parametre validasyonu
- Logging
- Call sequence kontrolü

---

## Verify - Do?rulama

Verify, mock metodun ça?r?l?p ça?r?lmad???n? kontrol eder.

### 1. Temel Verify

```csharp
[Fact]
public void BasicVerify()
{
    var mock = new Mock<IRepository>();
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask);
    
    mock.Object.AddAsync(new Product()).Wait();
    
    // Metod ça?r?ld? m??
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()));
}
```

### 2. Times - Kaç Kez Ça?r?ld??

```csharp
[Fact]
public void VerifyWithTimes()
{
    var mock = new Mock<IRepository>();
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask);
    
    var product = new Product();
    mock.Object.AddAsync(product).Wait();
    mock.Object.AddAsync(product).Wait();
    
    // Times seçenekleri:
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Exactly(2));
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.AtLeast(1));
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.AtMost(3));
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Never); // FAIL
}
```

**Times Seçenekleri:**

| Seçenek | Aç?klama | Örnek |
|---------|----------|-------|
| `Times.Once` | Tam 1 kez | `Times.Once` |
| `Times.Never` | Hiç | `Times.Never` |
| `Times.Exactly(n)` | Tam n kez | `Times.Exactly(3)` |
| `Times.AtLeast(n)` | En az n kez | `Times.AtLeast(2)` |
| `Times.AtMost(n)` | En fazla n kez | `Times.AtMost(5)` |
| `Times.Between(n, m, range)` | n ve m aras? | `Times.Between(1, 5, Range.Inclusive)` |

### 3. Belirli Parametre ile Verify

```csharp
[Fact]
public void VerifyWithSpecificParameter()
{
    var mock = new Mock<IRepository>();
    mock.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
        .ReturnsAsync(new Product());
    
    mock.Object.GetByIdAsync(42).Wait();
    
    // Tam olarak 42 ile ça?r?ld? m??
    mock.Verify(x => x.GetByIdAsync(42), Times.Once);
    
    // 100 ile ça?r?lmad?
    mock.Verify(x => x.GetByIdAsync(100), Times.Never);
}
```

### 4. VerifyAll - Tüm Setup'lar? Do?rula

```csharp
[Fact]
public void VerifyAll()
{
    var mock = new Mock<IRepository>();
    
    // Verifiable ile i?aretle
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask)
        .Verifiable();
    
    mock.Setup(x => x.SaveAsync())
        .Returns(Task.CompletedTask)
        .Verifiable();
    
    // Ça?r?lar? yap
    mock.Object.AddAsync(new Product()).Wait();
    mock.Object.SaveAsync().Wait();
    
    // Tüm verifiable setup'lar ça?r?ld? m??
    mock.Verify();
}
```

### 5. VerifyNoOtherCalls - Ba?ka Ça?r? Yok

```csharp
[Fact]
public void VerifyNoOtherCalls()
{
    var mock = new Mock<IRepository>();
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask);
    
    mock.Object.AddAsync(new Product()).Wait();
    
    // Sadece AddAsync ça?r?ld? m??
    mock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
    mock.VerifyNoOtherCalls(); // Ba?ka metod ça?r?lmad?ysa geçer
}
```

### 6. VerifyGet / VerifySet - Property Do?rulama

```csharp
[Fact]
public void VerifyPropertyAccess()
{
    var mock = new Mock<IProduct>();
    mock.SetupAllProperties();
    
    var product = mock.Object;
    product.Name = "Test";
    var name = product.Name;
    
    // Property set edildi mi?
    mock.VerifySet(p => p.Name = "Test", Times.Once);
    
    // Property okundu mu?
    mock.VerifyGet(p => p.Name, Times.Once);
}
```

---

## Property ??lemleri

### 1. SetupProperty - Auto-Property

```csharp
[Fact]
public void SetupSingleProperty()
{
    var mock = new Mock<Product>();
    
    // Name property'sini auto-property yap
    mock.SetupProperty(p => p.Name);
    
    var product = mock.Object;
    product.Name = "Test Product";
    
    Assert.Equal("Test Product", product.Name);
}
```

### 2. SetupAllProperties - Tüm Property'ler

```csharp
[Fact]
public void SetupAllProperties()
{
    var mock = new Mock<Product>();
    
    // Tüm property'leri auto-property yap
    mock.SetupAllProperties();
    
    var product = mock.Object;
    product.Name = "Product A";
    product.Stock = 100;
    product.Price = 99.99m;
    
    // Tüm de?erler saklan?r
    Assert.Equal("Product A", product.Name);
    Assert.Equal(100, product.Stock);
    Assert.Equal(99.99m, product.Price);
}
```

### 3. SetupGet / SetupSet - Property Setup

```csharp
[Fact]
public void SetupPropertyGetSet()
{
    var mock = new Mock<IConfiguration>();
    
    // Get setup
    mock.SetupGet(x => x.ConnectionString)
        .Returns("Server=localhost");
    
    // Set setup
    mock.SetupSet(x => x.ConnectionString = It.IsAny<string>())
        .Callback<string>(value => Console.WriteLine($"Setting: {value}"));
    
    var config = mock.Object;
    Assert.Equal("Server=localhost", config.ConnectionString);
}
```

---

## ?leri Seviye Özellikler

### 1. InSequence - S?ral? Ça?r? Kontrolü

```csharp
[Fact]
public void VerifyCallSequence()
{
    var mockRepo = new Mock<IRepository>();
    var mockUow = new Mock<IUnitOfWork>();
    
    var sequence = new MockSequence();
    
    // Önce repository, sonra unit of work ça?r?lmal?
    mockRepo.InSequence(sequence)
        .Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask);
    
    mockUow.InSequence(sequence)
        .Setup(x => x.CommitAsync())
        .Returns(Task.CompletedTask);
    
    // Do?ru s?ra
    mockRepo.Object.AddAsync(new Product()).Wait();
    mockUow.Object.CommitAsync().Wait();
    
    // Ters s?ra olsayd? hata verirdi!
}
```

### 2. MockRepository - Merkezi Yönetim

```csharp
[Fact]
public void UseMockRepository()
{
    // Tüm mock'lar? tek yerden yönet
    var repository = new MockRepository(MockBehavior.Strict);
    
    var mock1 = repository.Create<IRepository>();
    var mock2 = repository.Create<IUnitOfWork>();
    
    // Setup'lar...
    
    // Tüm mock'lar? ayn? anda verify et
    repository.Verify();
}
```

### 3. LINQ to Mocks

```csharp
[Fact]
public void LinqToMocks()
{
    // Daha k?sa syntax
    var repository = Mock.Of<IRepository>(r =>
        r.GetByIdAsync(1) == Task.FromResult(new Product { Id = 1 }) &&
        r.ExistsAsync(1) == Task.FromResult(true));
    
    var result = repository.GetByIdAsync(1).Result;
    Assert.Equal(1, result.Id);
}
```

### 4. As<T> - Ek Interface

```csharp
[Fact]
public void MockAdditionalInterface()
{
    var mock = new Mock<IRepository>();
    
    // IDisposable ekle
    mock.As<IDisposable>()
        .Setup(x => x.Dispose());
    
    var repository = mock.Object;
    Assert.True(repository is IDisposable);
}
```

### 5. Protected Members

```csharp
[Fact]
public void MockProtectedMethod()
{
    var mock = new Mock<BaseService>();
    
    // Protected metod mock'la
    mock.Protected()
        .Setup<Task<bool>>("ValidateAsync", ItExpr.IsAny<int>())
        .ReturnsAsync(true);
}
```

### 6. CallBase - Gerçek ?mplementasyon

```csharp
[Fact]
public void CallBaseImplementation()
{
    var mock = new Mock<BaseClass>
    {
        CallBase = true // Gerçek metodlar? ça??r
    };
    
    // Setup olmayan metodlar gerçek implementasyonu kullan?r
}
```

### 7. DefaultValue Ayar?

```csharp
[Fact]
public void SetDefaultValue()
{
    // Empty: default(T) döner
    var mock1 = new Mock<IRepository>
    {
        DefaultValue = DefaultValue.Empty
    };
    
    // Mock: Otomatik mock döner
    var mock2 = new Mock<IRepository>
    {
        DefaultValue = DefaultValue.Mock
    };
}
```

### 8. Reset - Setup'lar? Temizle

```csharp
[Fact]
public void ResetMock()
{
    var mock = new Mock<IRepository>();
    
    mock.Setup(x => x.GetByIdAsync(1))
        .ReturnsAsync(new Product());
    
    // Tüm setup'lar? temizle
    mock.Reset();
    
    // Art?k null döner
    var result = mock.Object.GetByIdAsync(1).Result;
    Assert.Null(result);
}
```

### 9. Invocations - Ça?r? Geçmi?i

```csharp
[Fact]
public void InspectInvocations()
{
    var mock = new Mock<IRepository>();
    mock.Setup(x => x.AddAsync(It.IsAny<Product>()))
        .Returns(Task.CompletedTask);
    
    mock.Object.AddAsync(new Product { Id = 1 }).Wait();
    mock.Object.AddAsync(new Product { Id = 2 }).Wait();
    
    // Tüm ça?r?lar? gör
    Assert.Equal(2, mock.Invocations.Count);
    
    // ?lk ça?r?n?n detaylar?
    var firstCall = mock.Invocations[0];
    Assert.Equal("AddAsync", firstCall.Method.Name);
}
```

---

## Best Practices

### ? Yap?lmas? Gerekenler

#### 1. Sadece Interface ve Abstract Class Mock'la

```csharp
// ? GOOD
var mock = new Mock<IRepository>();

// ? BAD - Concrete class
var mock = new Mock<ProductRepository>();
```

#### 2. Test Ba??na Bir Mock Instance

```csharp
public class MyTests
{
    private Mock<IRepository> _mockRepo;
    
    public MyTests()
    {
        // Her test için yeni instance
        _mockRepo = new Mock<IRepository>();
    }
}
```

#### 3. Setup'lar? Test Metodunda Yap

```csharp
[Fact]
public void MyTest()
{
    // ? GOOD - Test içinde setup
    _mockRepo.Setup(x => x.GetByIdAsync(1))
        .ReturnsAsync(new Product());
    
    // Test...
}
```

#### 4. Verify'? Kullan

```csharp
[Fact]
public void MyTest()
{
    // Act
    service.DoSomething();
    
    // ? GOOD - Davran??? do?rula
    _mockRepo.Verify(x => x.SaveAsync(), Times.Once);
}
```

#### 5. Anlaml? Setup'lar

```csharp
// ? GOOD - Aç?klay?c?
mock.Setup(x => x.GetByIdAsync(It.Is<int>(id => id > 0)))
    .ReturnsAsync(new Product());

// ? BAD - Çok genel
mock.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
    .ReturnsAsync(new Product());
```

### ? Yap?lmamas? Gerekenler

#### 1. Over-Mocking

```csharp
// ? BAD - Çok fazla mock
var mock1 = new Mock<IRepo1>();
var mock2 = new Mock<IRepo2>();
var mock3 = new Mock<IRepo3>();
var mock4 = new Mock<IRepo4>();
// ... (Kod refactoring'e ihtiyaç var)
```

#### 2. Gereksiz Verify

```csharp
[Fact]
public void MyTest()
{
    // ? BAD - Her ?eyi verify etme
    mock.Verify(x => x.Method1(), Times.Once);
    mock.Verify(x => x.Method2(), Times.Once);
    mock.Verify(x => x.Method3(), Times.Once);
    // Sadece önemli olanlar? verify et!
}
```

#### 3. Strict Mode Her Yerde

```csharp
// ? BAD - Varsay?lan olarak strict
var mock = new Mock<IRepository>(MockBehavior.Strict);
// Strict sadece gerekti?inde kullan
```

#### 4. State Testing yerine Behavior Testing

```csharp
// ? BAD - State'i test et
private int _callCount = 0;
mock.Setup(x => x.Save()).Callback(() => _callCount++);
Assert.Equal(1, _callCount);

// ? GOOD - Behavior'? test et
mock.Verify(x => x.Save(), Times.Once);
```

---

## Özet Tablosu

### En Çok Kullan?lan Özellikler

| Özellik | Kullan?m | Amaç |
|---------|----------|------|
| `Setup()` | `mock.Setup(x => x.Method())` | Metod davran??? tan?mla |
| `Returns()` | `.Returns(value)` | De?er dön |
| `ReturnsAsync()` | `.ReturnsAsync(value)` | Async de?er dön |
| `Throws()` | `.Throws<Exception>()` | Exception f?rlat |
| `Callback()` | `.Callback(() => {...})` | Yan etki |
| `Verify()` | `mock.Verify(x => x.Method())` | Ça?r?ld? m?? |
| `It.IsAny<T>()` | `It.IsAny<int>()` | Herhangi bir de?er |
| `It.Is<T>()` | `It.Is<int>(x => x > 0)` | Ko?ullu |
| `Times` | `Times.Once`, `Times.Never` | Kaç kez? |

### Matcher'lar

| Matcher | Aç?klama | Örnek |
|---------|----------|-------|
| `It.IsAny<T>()` | Herhangi bir T | `It.IsAny<int>()` |
| `It.Is<T>(predicate)` | Ko?ula uyan T | `It.Is<int>(x => x > 0)` |
| `It.IsInRange<T>()` | Aral?kta T | `It.IsInRange(1, 10, Range.Inclusive)` |
| `It.IsRegex()` | Regex e?le?en string | `It.IsRegex("^test")` |
| `It.IsNotNull<T>()` | Null olmayan T | `It.IsNotNull<string>()` |

---

## Test Çal??t?rma

```bash
# Tüm Moq testleri
dotnet test --filter "FullyQualifiedName~MoqComprehensiveFeatureTests"

# Belirli bir feature testi
dotnet test --filter "FullyQualifiedName~Feature01"
```

---

## Kaynaklar

- ?? [Moq GitHub](https://github.com/moq/moq4)
- ?? [Moq Quickstart](https://github.com/moq/moq4/wiki/Quickstart)
- ?? [Unit Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)

---

## Sonuç

Moq, .NET unit testing için güçlü ve esnek bir kütüphanedir. Bu rehberde:

? 40+ Moq özelli?i gösterildi
? Gerçek örneklerle aç?kland?
? Best practices payla??ld?
? Yayg?n hatalar belirtildi

**Önemli:** Mock'lar test kolayl??? sa?lar ama a??r? kullan?m kodunuzu test edilemez hale getirebilir. Mock'lar? ak?ll?ca kullan?n!

---

**Happy Mocking!** ???
