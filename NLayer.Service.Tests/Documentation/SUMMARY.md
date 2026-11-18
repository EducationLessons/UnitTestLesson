# Test Double Örnekleri - Özet

Bu projede toplam **36 test** ile test double kavramlar? gösterilmi?tir.

## ?? Dosya Yap?s?

### Moq ile Yaz?lm?? Örnekler (Framework Kullanarak)
| Dosya | Test Say?s? | Aç?klama |
|-------|-------------|-----------|
| `DummyObjectExampleTests.cs` | 2 | Dummy object örnekleri |
| `StubExampleTests.cs` | 4 | Stub örnekleri |
| `SpyExampleTests.cs` | 5 | Spy örnekleri |
| `MockExampleTests.cs` | 7 | Mock örnekleri |
| **Alt Toplam** | **18** | |

### Manuel Yaz?lm?? Örnekler (Framework Kullanmadan)
| Dosya | Test Say?s? | Aç?klama |
|-------|-------------|-----------|
| `ManualStubExampleTests.cs` | 4 | Manuel stub implementasyonu |
| `ManualSpyExampleTests.cs` | 7 | Manuel spy implementasyonu |
| `ManualMockExampleTests.cs` | 7 | Manuel mock implementasyonu |
| **Alt Toplam** | **18** | |

### Dokümantasyon
| Dosya | Dil | ?çerik |
|-------|-----|--------|
| `TEST_DOUBLES_README.md` | ?ngilizce | Moq örnekleri için rehber |
| `MANUAL_TEST_DOUBLES_README.md` | Türkçe | Manuel implementasyon rehberi |

**TOPLAM: 36 Test** ?

---

## ?? Test Double Türleri

### 1. Dummy (Kukla)
```csharp
// Sadece parametre listesini doldurmak için kullan?l?r
var dummyUnitOfWork = new Mock<IUnitOfWork>();
var service = new Service<Product>(mockRepository.Object, dummyUnitOfWork.Object);
// dummyUnitOfWork hiç ça?r?lmaz
```

**Özellik**: Gerekli ama kullan?lmayan ba??ml?l?klar için

---

### 2. Stub (Saplama)
```csharp
// Moq ile
stubRepository.Setup(x => x.GetByIdAsync(1))
    .ReturnsAsync(stubProduct);

// Manuel
public Task<Product> GetByIdAsync(int id)
{
    return Task.FromResult(_productToReturn); // Sabit veri
}
```

**Özellik**: Önceden tan?mlanm?? veri döndürür

---

### 3. Spy (Casus)
```csharp
// Moq ile
spyRepository.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);

// Manuel
public int AddAsyncCallCount { get; private set; }
public List<Product> AddedProducts { get; } = new();

public Task AddAsync(Product entity)
{
    AddAsyncCallCount++;
    AddedProducts.Add(entity);
    return Task.CompletedTask;
}
```

**Özellik**: Ça?r?lar? kaydeder, sonra do?rulama yap?l?r

---

### 4. Mock (Taklit)
```csharp
// Moq ile
var mockRepository = new Mock<IGenericRepository<Product>>(MockBehavior.Strict);
mockRepository.Setup(x => x.AddAsync(product)).Returns(Task.CompletedTask);
mockRepository.Verify();

// Manuel
public void ExpectAddAsync(Product expectedProduct, int expectedTimes = 1)
{
    _expectations["AddAsync"] = new ExpectedCall { /* ... */ };
}

public void Verify()
{
    // Beklentiler kar??lanmad?ysa exception f?rlat?r
}
```

**Özellik**: Önceden tan?mlanan beklentileri do?rular

---

## ?? Kar??la?t?rma

| Özellik | Dummy | Stub | Spy | Mock |
|---------|-------|------|-----|------|
| **Veri Sa?lar** | ? | ? | ? | ? |
| **Kay?t Tutar** | ? | ? | ? | ? |
| **Do?rulama** | ? | ? | Sonradan | Önceden+Sonradan |
| **Beklenti** | Yok | Yok | Yok | Var |
| **Karma??kl?k** | En Dü?ük | Dü?ük | Orta | Yüksek |

---

## ?? Testleri Çal??t?rma

### Tüm Testler
```bash
dotnet test NLayer.Service.Tests
```

### Moq Örnekleri
```bash
dotnet test --filter "FullyQualifiedName~DummyObjectExampleTests|FullyQualifiedName~StubExampleTests|FullyQualifiedName~SpyExampleTests|FullyQualifiedName~MockExampleTests"
```

### Manuel Örnekler
```bash
dotnet test --filter "FullyQualifiedName~ManualStubExampleTests|FullyQualifiedName~ManualSpyExampleTests|FullyQualifiedName~ManualMockExampleTests"
```

### Tekil Dosyalar
```bash
# Sadece Stub örnekleri
dotnet test --filter "FullyQualifiedName~StubExampleTests"
dotnet test --filter "FullyQualifiedName~ManualStubExampleTests"

# Sadece Spy örnekleri
dotnet test --filter "FullyQualifiedName~SpyExampleTests"
dotnet test --filter "FullyQualifiedName~ManualSpyExampleTests"

# Sadece Mock örnekleri
dotnet test --filter "FullyQualifiedName~MockExampleTests"
dotnet test --filter "FullyQualifiedName~ManualMockExampleTests"
```

---

## ?? Ana Farklar: Spy vs Mock

### Spy (Casus)
```csharp
// 1. Test çal??t?r?l?r
service.AddAsync(product).Wait();

// 2. SONRA kontrol edilir
Assert.Equal(1, spy.AddAsyncCallCount);
```
? **Sonradan do?rulama**
? **Esnek** - beklenmeyen ça?r?lara izin verir

### Mock (Taklit)
```csharp
// 1. Beklentiler ÖNCE tan?mlan?r
mock.ExpectAddAsync(product, times: 1);

// 2. Test çal??t?r?l?r
service.AddAsync(product).Wait();

// 3. Beklentiler do?rulan?r
mock.Verify();
```
? **Önceden tan?mlama**
? **Strict** - beklenmeyen ça?r?larda hata f?rlat?r

---

## ?? Ö?renme Yolu

1. **Dummy** ile ba?la - En basit
2. **Stub** ile devam et - Veri sa?lama
3. **Spy** ile ilerle - Kay?t tutma
4. **Mock** ile tamamla - Kesin do?rulama

### Öneri
- ?? **Ö?renmek için**: Manuel implementasyonlar? incele
- ?? **Production için**: Moq kullan

---

## ?? Detayl? Dokümantasyon

- **Moq Örnekleri**: `TEST_DOUBLES_README.md`
- **Manuel Örnekler**: `MANUAL_TEST_DOUBLES_README.md`

---

## ? Test Sonuçlar?

```
Test summary: total: 36, failed: 0, succeeded: 36, skipped: 0
```

Tüm testler ba?ar?yla çal???yor! ??

---

## ??? Kullan?lan Teknolojiler

- **.NET 10**
- **xUnit** - Test framework
- **Moq** - Mocking library
- **MockQueryable.Moq** - Async queryable deste?i
- **FluentAssertions** - Assertion library

---

## ?? Notlar

### Moq vs Manuel

**Manuel Yazman?n Avantajlar?:**
- ? Test double'lar?n nas?l çal??t???n? ö?renirsiniz
- ? Tam kontrol sahibi olursunuz
- ? Framework ba??ml?l??? olmaz
- ? Debug etmesi kolay

**Moq Kullanman?n Avantajlar?:**
- ? Daha az kod yazars?n?z
- ? Daha h?zl? geli?tirme
- ? Bak?m? kolay
- ? Standart yakla??m

---

## ?? Özet

Bu proje ile:
- ? 4 farkl? test double türünü ö?rendiniz
- ? Hem Moq ile hem manuel nas?l yaz?laca??n? gördünüz
- ? 36 farkl? test örne?i inceleyebilirsiniz
- ? Gerçek dünya senaryolar?nda nas?l kullan?laca??n? ö?rendiniz

**Happy Testing!** ??
