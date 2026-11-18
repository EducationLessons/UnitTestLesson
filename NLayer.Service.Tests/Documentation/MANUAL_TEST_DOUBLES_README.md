# Manuel Test Double ?mplementasyonlar? (Moq Kullanmadan)

Bu döküman, test double'lar?n?n (Stub, Spy, Mock) Moq gibi bir framework kullanmadan manuel olarak nas?l yaz?ld???n? aç?klar.

## ?çindekiler
1. [Stub Nedir?](#stub-nedir)
2. [Spy Nedir?](#spy-nedir)
3. [Mock Nedir?](#mock-nedir)
4. [Aralar?ndaki Farklar](#aralar?ndaki-farklar)

---

## Stub Nedir?

### Tan?m
**Stub**, önceden tan?mlanm?? cevaplar dönen basit bir test double'd?r. Stub'lar nas?l ça?r?ld?klar?n? umursamazlar, sadece sabit veri dönerler.

### Manuel Stub Örne?i

```csharp
// Manuel Stub Implementation
private class ProductRepositoryStub : IGenericRepository<Product>
{
    private readonly Product _productToReturn;
    
    public ProductRepositoryStub(Product productToReturn = null)
    {
        _productToReturn = productToReturn;
    }

    public Task<Product> GetByIdAsync(int id)
    {
        // Stub: Her zaman ayn? ürünü döner, id önemli de?il
        return Task.FromResult(_productToReturn);
    }

    public Task<bool> AnyAsync(Expression<Func<Product, bool>> expression)
    {
        // Stub: Her zaman true döner, expression önemli de?il
        return Task.FromResult(true);
    }
    
    // Di?er metodlar bo? veya minimal implementasyon
    public Task AddAsync(Product entity) => Task.CompletedTask;
    public void Update(Product entity) { }
}
```

### Stub Özellikleri

? **Basit**: En basit test double türü
? **Sabit Veri**: Her zaman ayn? cevab? döner
? **Kay?t Tutmaz**: Metodlar?n kaç kez ça?r?ld???n? takip etmez
? **Do?rulama Yok**: Verify gibi kontroller yapmaz

### Ne Zaman Kullan?l?r?

- Test için sadece veri sa?lamak gerekti?inde
- Metodun nas?l ça?r?ld??? önemli olmad???nda
- En basit çözüm yeterli oldu?unda

### Örnek Test

```csharp
[Fact]
public void GetByIdAsync_WithManualStub_ShouldReturnPredefinedProduct()
{
    // Arrange
    var expectedProduct = new Product { Id = 1, Name = "Stubbed Product" };
    var stubRepository = new ProductRepositoryStub(productToReturn: expectedProduct);
    var service = new Service<Product>(stubRepository, new UnitOfWorkStub());

    // Act
    var result = service.GetByIdAsync(1).Result;

    // Assert - Sadece dönü? de?erini kontrol ederiz
    Assert.Equal(expectedProduct.Id, result.Id);
    Assert.Equal(expectedProduct.Name, result.Name);
}
```

---

## Spy Nedir?

### Tan?m
**Spy**, metodlar?n nas?l ça?r?ld???n? kaydeden bir test double'd?r. Hangi metodlar?n kaç kez, hangi parametrelerle ça?r?ld???n? takip eder.

### Manuel Spy Örne?i

```csharp
// Manuel Spy Implementation
private class ProductRepositorySpy : IGenericRepository<Product>
{
    // Spy: Ça?r? say?lar?n? kaydeder
    public int AddAsyncCallCount { get; private set; }
    public int UpdateCallCount { get; private set; }
    public int RemoveCallCount { get; private set; }

    // Spy: Parametreleri kaydeder
    public List<Product> AddedProducts { get; } = new();
    public List<Product> UpdatedProducts { get; } = new();
    public List<Product> RemovedProducts { get; } = new();

    // Spy: Ça?r? s?ras?n? kaydeder
    public List<string> CallSequence { get; } = new();

    public Task AddAsync(Product entity)
    {
        // Spy: Her ça?r?y? kaydeder
        AddAsyncCallCount++;
        AddedProducts.Add(entity);
        CallSequence.Add($"AddAsync(Id={entity.Id})");
        return Task.CompletedTask;
    }

    public void Update(Product entity)
    {
        // Spy: Güncelleme ça?r?lar?n? kaydeder
        UpdateCallCount++;
        UpdatedProducts.Add(entity);
        CallSequence.Add($"Update(Id={entity.Id})");
    }

    public void Remove(Product entity)
    {
        // Spy: Silme i?lemlerini kaydeder
        RemoveCallCount++;
        RemovedProducts.Add(entity);
        CallSequence.Add($"Remove(Id={entity.Id})");
    }
}
```

### Spy Özellikleri

? **Kay?t Tutar**: Tüm ça?r?lar? kaydeder
? **Parametre Yakalama**: Metodlara geçilen parametreleri saklar
? **S?ra Takibi**: Metodlar?n ça?r?lma s?ras?n? tutar
? **Sonradan Do?rulama**: Test bittikten sonra kay?tlar? kontrol eder

### Ne Zaman Kullan?l?r?

- Bir metodun ça?r?l?p ça?r?lmad???n? kontrol etmek için
- Metodlar?n do?ru s?rayla ça?r?ld???n? do?rulamak için
- Metodlara geçilen parametreleri incelemek için
- Yan etkileri (side effects) test etmek için

### Örnek Test

```csharp
[Fact]
public void AddAsync_WithManualSpy_ShouldRecordMethodCall()
{
    // Arrange
    var spyRepository = new ProductRepositorySpy();
    var product = new Product { Id = 1, Name = "Test Product" };
    var service = new Service<Product>(spyRepository, new UnitOfWorkSpy());

    // Act
    service.AddAsync(product).Wait();

    // Assert - Spy kay?tlar?n? kontrol ederiz
    Assert.Equal(1, spyRepository.AddAsyncCallCount);
    Assert.Single(spyRepository.AddedProducts);
    Assert.Equal(product.Id, spyRepository.AddedProducts[0].Id);
    Assert.Contains("AddAsync(Id=1)", spyRepository.CallSequence);
}
```

```csharp
[Fact]
public void AddAsync_WithManualSpy_ShouldRecordCallSequence()
{
    // Arrange
    var spyRepository = new ProductRepositorySpy();
    var spyUnitOfWork = new UnitOfWorkSpy();
    var product = new Product { Id = 5, Name = "Test" };
    var service = new Service<Product>(spyRepository, spyUnitOfWork);

    // Act
    service.AddAsync(product).Wait();

    // Assert - Ça?r? s?ras?n? kontrol ederiz
    Assert.Contains("AddAsync(Id=5)", spyRepository.CallSequence);
    Assert.Contains("CommitAsync", spyUnitOfWork.CallSequence);
}
```

---

## Mock Nedir?

### Tan?m
**Mock**, önceden tan?mlanan beklentilere (expectations) göre çal??an ve bu beklentilerin kar??lan?p kar??lanmad???n? do?rulayan bir test double'd?r. Spy'dan farkl? olarak, beklentiler testten ÖNCE tan?mlan?r.

### Manuel Mock Örne?i

```csharp
// Manuel Mock Implementation
private class ProductRepositoryMock : IGenericRepository<Product>
{
    private readonly bool _strictMode;
    private readonly Dictionary<string, ExpectedCall> _expectations = new();
    private readonly List<string> _actualCalls = new();

    public ProductRepositoryMock(bool strictMode = true)
    {
        _strictMode = strictMode;
    }

    // Mock: Beklentileri tan?mla
    public void ExpectAddAsync(Product expectedProduct, int expectedTimes = 1)
    {
        _expectations["AddAsync"] = new ExpectedCall
        {
            MethodName = "AddAsync",
            ExpectedTimes = expectedTimes,
            ExpectedParameter = expectedProduct
        };
    }

    // Mock: Beklentileri do?rula
    public void Verify()
    {
        foreach (var expectation in _expectations.Values)
        {
            var actualCount = _actualCalls.Count(c => c.StartsWith(expectation.MethodName));
            
            if (actualCount != expectation.ExpectedTimes)
            {
                throw new MockVerificationException(
                    $"Expected {expectation.MethodName} to be called {expectation.ExpectedTimes} time(s), " +
                    $"but was called {actualCount} time(s)");
            }
        }
    }

    public Task AddAsync(Product entity)
    {
        _actualCalls.Add($"AddAsync({entity.Id})");

        // Mock: Beklentiye uygun mu kontrol et
        if (_expectations.TryGetValue("AddAsync", out var expectation))
        {
            var expected = expectation.ExpectedParameter as Product;
            if (_strictMode && expected != null && expected.Id != entity.Id)
            {
                throw new MockVerificationException(
                    $"Expected AddAsync with Product.Id={expected.Id}, " +
                    $"but got Product.Id={entity.Id}");
            }
        }
        else if (_strictMode)
        {
            // Strict mode: Beklenmeyen ça?r?larda hata f?rlat
            throw new MockVerificationException($"Unexpected call to AddAsync");
        }

        return Task.CompletedTask;
    }
}
```

### Mock Özellikleri

? **Strict Beklentiler**: Tam olarak ne beklendi?ini tan?mlar
? **Önceden Tan?mlama**: Beklentiler test ba??nda belirlenir
? **H?zl? Hata**: Beklentiye uymayan ça?r?da an?nda hata verir
? **Kesin Do?rulama**: Hem ne ça?r?ld? hem nas?l ça?r?ld? kontrolü

### Ne Zaman Kullan?l?r?

- Belirli metodlar?n belirli parametrelerle ça?r?lmas? gerekti?inde
- Ça?r? s?ras? kritik oldu?unda
- Beklenmeyen ça?r?lar?n olmamas? gerekti?inde
- Karma??k etkile?imleri test etmek için

### Örnek Test

```csharp
[Fact]
public void AddAsync_WithManualMock_ShouldMeetExpectations()
{
    // Arrange
    var mockRepository = new ProductRepositoryMock(strictMode: true);
    var mockUnitOfWork = new UnitOfWorkMock(strictMode: true);
    
    var product = new Product { Id = 1, Name = "Test Product" };

    // Mock: Beklentileri tan?mla (testten ÖNCE)
    mockRepository.ExpectAddAsync(product, expectedTimes: 1);
    mockUnitOfWork.ExpectCommitAsync(times: 1);

    var service = new Service<Product>(mockRepository, mockUnitOfWork);

    // Act
    service.AddAsync(product).Wait();

    // Assert - Mock beklentileri do?rular
    mockRepository.Verify();
    mockUnitOfWork.Verify();
}
```

```csharp
[Fact]
public void AddAsync_WithWrongProduct_ShouldFailMockVerification()
{
    // Arrange
    var mockRepository = new ProductRepositoryMock(strictMode: true);
    var expectedProduct = new Product { Id = 1, Name = "Expected" };
    var actualProduct = new Product { Id = 2, Name = "Actual" };

    // Mock: Id=1 olan ürün bekliyor
    mockRepository.ExpectAddAsync(expectedProduct, expectedTimes: 1);

    var service = new Service<Product>(mockRepository, new UnitOfWorkMock());

    // Act & Assert - Mock hata f?rlat?r çünkü farkl? ürün kullan?ld?
    var exception = Assert.Throws<AggregateException>(
        () => service.AddAsync(actualProduct).Wait());
    
    Assert.Contains("Expected AddAsync with Product.Id=1, but got Product.Id=2", 
        exception.InnerException.Message);
}
```

---

## Aralar?ndaki Farklar

### Kar??la?t?rma Tablosu

| Özellik | Stub | Spy | Mock |
|---------|------|-----|------|
| **Amac?** | Veri sa?lama | Ça?r?lar? kaydetme | Beklentileri do?rulama |
| **Kay?t Tutar m??** | ? Hay?r | ? Evet | ? Evet |
| **Do?rulama** | Yok | Sonradan | Önceden + Sonradan |
| **Hata Zaman?** | - | Test sonunda | Hemen (strict mode) |
| **Karma??kl?k** | Dü?ük | Orta | Yüksek |
| **Esneklik** | Yüksek | Orta | Dü?ük |

### Kod Kar??la?t?rmas?

#### Stub - Sadece Veri Döner
```csharp
// STUB: Basit, sadece veri sa?lar
public Task<Product> GetByIdAsync(int id)
{
    return Task.FromResult(_productToReturn); // Hep ayn? ürünü döner
}
```

#### Spy - Kaydeder ve Sonra Kontrol Edilir
```csharp
// SPY: Ça?r?y? kaydeder
public Task AddAsync(Product entity)
{
    AddAsyncCallCount++;              // Sayac? art?r
    AddedProducts.Add(entity);        // Parametreyi sakla
    CallSequence.Add("AddAsync");     // S?ray? kaydet
    return Task.CompletedTask;
}

// Test'te kontrol edilir
Assert.Equal(1, spy.AddAsyncCallCount);
```

#### Mock - Beklenti Tan?mlar ve Do?rular
```csharp
// MOCK: Beklentileri kontrol eder
public Task AddAsync(Product entity)
{
    // Beklenen ürün mü kontrol et
    if (expected.Id != entity.Id)
        throw new MockVerificationException("Wrong product!");
    
    return Task.CompletedTask;
}

// Test ba??nda tan?mlan?r
mock.ExpectAddAsync(product, times: 1);

// Test sonunda do?rulan?r
mock.Verify();
```

### Kullan?m Senaryolar?

#### Stub Kullan?m?
```csharp
// Senaryo: Sadece veri gerekli, ça?r? detaylar? önemli de?il
var stub = new ProductRepositoryStub(product);
var result = service.GetByIdAsync(1).Result;
Assert.Equal("Test", result.Name);
```

#### Spy Kullan?m?
```csharp
// Senaryo: Metodun ça?r?l?p ça?r?lmad???n? kontrol etmek
var spy = new ProductRepositorySpy();
service.AddAsync(product).Wait();
Assert.Equal(1, spy.AddAsyncCallCount);
Assert.Equal(product.Id, spy.AddedProducts[0].Id);
```

#### Mock Kullan?m?
```csharp
// Senaryo: Kesin beklentiler var, strict kontrol gerekli
var mock = new ProductRepositoryMock(strictMode: true);
mock.ExpectAddAsync(product, times: 1);
service.AddAsync(product).Wait();
mock.Verify(); // Beklentiler kar??lanmazsa hata f?rlat?r
```

---

## Önemli Notlar

### 1. Stub En Basiti
- Minimum kod
- Maksimum esneklik
- Test odakl? de?il, veri odakl?

### 2. Spy Orta Seviye
- Ça?r?lar? kaydeder
- Test sonunda kontrol edilir
- Daha fazla kod ama daha fazla bilgi

### 3. Mock En Karma??k
- Strict kontrol
- Beklentiler önceden tan?mlan?r
- An?nda hata (strict mode)
- En fazla kod ama en kesin do?rulama

---

## Test Çal??t?rma

```bash
# Tüm manuel test double örneklerini çal??t?r
dotnet test --filter "FullyQualifiedName~ManualStubExampleTests|FullyQualifiedName~ManualSpyExampleTests|FullyQualifiedName~ManualMockExampleTests"

# Sadece stub testleri
dotnet test --filter "FullyQualifiedName~ManualStubExampleTests"

# Sadece spy testleri
dotnet test --filter "FullyQualifiedName~ManualSpyExampleTests"

# Sadece mock testleri
dotnet test --filter "FullyQualifiedName~ManualMockExampleTests"
```

---

## Sonuç

### Ne Zaman Hangisi?

1. **Stub Kullan**: Sadece veri gerekli
2. **Spy Kullan**: Ça?r?lar? takip etmek gerekli
3. **Mock Kullan**: Kesin beklentiler ve strict do?rulama gerekli

### Framework vs Manuel

**Manuel Yazman?n Avantajlar?:**
- Test double'lar?n nas?l çal??t???n? ö?renirsiniz
- Tam kontrol sahibi olursunuz
- Framework ba??ml?l??? olmaz

**Moq Kullanman?n Avantajlar?:**
- Daha az kod yazars?n?z
- Daha h?zl? geli?tirme
- Bak?m? kolay

**Önerim:** Ö?renmek için manuel yaz?n, production'da Moq kullan?n!

---

## Dosyalar

- `ManualStubExampleTests.cs` - 4 test (Stub örnekleri)
- `ManualSpyExampleTests.cs` - 7 test (Spy örnekleri)
- `ManualMockExampleTests.cs` - 7 test (Mock örnekleri)

Toplam: **18 test** - Hepsi ba?ar?yla çal???yor! ?
