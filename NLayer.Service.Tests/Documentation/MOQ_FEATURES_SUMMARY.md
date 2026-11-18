# Moq Kütüphanesi - Özet

Bu döküman, Moq kütüphanesinin kapsaml? özelliklerini gösteren test s?n?f? ve dokümantasyon hakk?nda özet bilgi sa?lar.

## ?? Olu?turulan Dosyalar

| Dosya | Aç?klama | Test Say?s? |
|-------|----------|-------------|
| `MoqComprehensiveFeatureTests.cs` | 40 farkl? Moq özelli?ini gösteren test s?n?f? | 40 |
| `MOQ_COMPREHENSIVE_GUIDE.md` | Detayl? Türkçe dokümantasyon | - |

## ? Test Sonuçlar?

```
Test summary: total: 40, failed: 0, succeeded: 40, skipped: 0
```

Tüm testler ba?ar?yla çal???yor! ??

## ?? Kapsanan Konular

### 1. Temel Mock Olu?turma (2 test)
- ? Feature01: Basit mock olu?turma
- ? Feature02: Loose vs Strict behavior

### 2. Setup Metodlar? (5 test)
- ? Feature03: Temel metod setup
- ? Feature04: `It.IsAny<T>` kullan?m?
- ? Feature05: `It.Is<T>` ko?ullu e?le?tirme
- ? Feature06: `It.IsInRange` aral?k kontrolü
- ? Feature07: `It.IsRegex` regex e?le?tirme

### 3. Returns - Dönü? De?erleri (4 test)
- ? Feature08: Basit de?er dönme
- ? Feature09: Func ile dinamik dönü?
- ? Feature10: SetupSequence ile s?ral? dönü?ler
- ? Feature11: Exception f?rlatma

### 4. Callback - Yan Etkiler (3 test)
- ? Feature12: Basit callback
- ? Feature13: Parametreleri yakalama
- ? Feature14: Önce ve sonra callback

### 5. Verify - Do?rulama (6 test)
- ? Feature15: Metodun ça?r?lmas?n? do?rula
- ? Feature16: Times ile kaç kez ça?r?ld?
- ? Feature17: Hiç ça?r?lmad? (Never)
- ? Feature18: Belirli parametre ile verify
- ? Feature19: VerifyAll - Tüm setup'lar? do?rula
- ? Feature20: VerifyNoOtherCalls

### 6. Property ??lemleri (2 test)
- ? Feature21: SetupProperty (Auto-property)
- ? Feature22: SetupAllProperties

### 7. Events (1 test)
- ? Feature23: Event f?rlatma

### 8. Protected Members (1 test)
- ? Feature24: Protected metod mock'lama

### 9. Recursive Mocks (1 test)
- ? Feature25: ?ç içe mock'lar

### 10. Mock Repository (1 test)
- ? Feature26: Merkezi mock yönetimi

### 11. LINQ to Mocks (1 test)
- ? Feature27: LINQ syntax ile mock

### 12. CallBase (1 test)
- ? Feature28: Gerçek implementasyon ça??rma

### 13. As<T> Interface (1 test)
- ? Feature29: Ek interface ekleme

### 14. Custom Matchers (1 test)
- ? Feature30: Özel e?le?tirme kurallar?

### 15. Mock Behavior (2 test)
- ? Feature31: DefaultValue.Empty
- ? Feature32: DefaultValue.Mock

### 16. Multiple Setups (1 test)
- ? Feature33: Ayn? metod için çoklu setup

### 17. Out/Ref Parameters (1 test)
- ? Feature34: Out parametreler (teorik)

### 18. Advanced Verification (2 test)
- ? Feature35: Özel hata mesaj? ile verify
- ? Feature36: Property get/set verify

### 19. InSequence (1 test)
- ? Feature37: Ça?r? s?ras?n? do?rula

### 20. Reset and Clear (2 test)
- ? Feature38: Setup'lar? temizleme
- ? Feature39: Invocations - Ça?r? geçmi?i

### 21. Conditional Setup (1 test)
- ? Feature40: Ko?ullu setup

## ?? Moq Özellik Kategorileri

### Temel Özellikler
```csharp
// Mock olu?turma
var mock = new Mock<IRepository>();

// Setup
mock.Setup(x => x.GetById(1)).Returns(product);

// Verify
mock.Verify(x => x.Save(), Times.Once);
```

### Matcher'lar
```csharp
It.IsAny<int>()                          // Herhangi bir de?er
It.Is<int>(x => x > 0)                   // Ko?ullu
It.IsInRange(1, 10, Range.Inclusive)    // Aral?k
It.IsRegex("^test")                      // Regex
```

### Dönü? De?erleri
```csharp
.Returns(value)              // Basit de?er
.ReturnsAsync(value)         // Async de?er
.Returns((int id) => ...)    // Func ile
.SetupSequence(...)          // S?ral? de?erler
.Throws<Exception>()         // Exception
```

### Callback ve Verify
```csharp
.Callback(() => {...})                   // Yan etki
.Callback<Product>(p => {...})           // Parametre yakala
.Verify(x => x.Method(), Times.Once)     // Do?rulama
.VerifyNoOtherCalls()                    // Ba?ka ça?r? yok
```

## ?? Dokümantasyon ?çeri?i

`MOQ_COMPREHENSIVE_GUIDE.md` dosyas? ?unlar? içerir:

1. **Moq Nedir?** - Temel tan?t?m
2. **Temel Kavramlar** - Mock, Behavior modlar?
3. **Mock Olu?turma** - Farkl? olu?turma yollar?
4. **Setup Metodlar?** - Tüm setup teknikleri
5. **Returns** - Dönü? de?eri yönetimi
6. **Callback** - Yan etkiler
7. **Verify** - Do?rulama teknikleri
8. **Property ??lemleri** - Property mock'lama
9. **?leri Seviye Özellikler** - 20+ ileri seviye özellik
10. **Best Practices** - En iyi uygulamalar
11. **Özet Tablolar?** - H?zl? referans

## ?? Testleri Çal??t?rma

```bash
# Tüm Moq feature testleri
dotnet test --filter "FullyQualifiedName~MoqComprehensiveFeatureTests"

# Belirli bir feature
dotnet test --filter "FullyQualifiedName~Feature01"

# Setup kategorisi (Feature03-07)
dotnet test --filter "FullyQualifiedName~Feature03|FullyQualifiedName~Feature04|FullyQualifiedName~Feature05|FullyQualifiedName~Feature06|FullyQualifiedName~Feature07"
```

## ?? Önemli Notlar

### Mock Behavior

#### Loose (Varsay?lan)
- Setup yap?lmayan metodlar `default(T)` döner
- Daha esnek, ço?u senaryo için uygun
- H?zl? test yaz?m?

#### Strict
- Setup yap?lmayan metodlar exception f?rlat?r
- Tüm ça?r?lar kontrollü olmal?
- Daha kat? test, daha fazla kontrol

### Matcher Kullan?m?

| Matcher | Ne Zaman Kullan? | Örnek |
|---------|------------------|-------|
| `It.IsAny<T>()` | Parametre önemli de?il | Her id için ayn? sonuç |
| `It.Is<T>(predicate)` | Ko?ul var | Sadece pozitif id'ler |
| `It.IsInRange()` | Aral?k kontrolü | 1-100 aras? |
| `It.IsRegex()` | String pattern | Email format? |

### Times Seçenekleri

```csharp
Times.Once                          // Tam 1 kez
Times.Never                         // Hiç
Times.Exactly(n)                    // Tam n kez
Times.AtLeast(n)                    // En az n kez
Times.AtMost(n)                     // En fazla n kez
Times.Between(n, m, Range.Inclusive) // n ve m aras?
```

## ?? Yayg?n Hatalar ve Çözümleri

### 1. Non-Virtual Member Hatas?
```csharp
// ? HATA: Property virtual de?il
var mock = new Mock<Product>();
mock.SetupProperty(p => p.Name);  // HATA!

// ? ÇÖZÜM: Interface kullan
var mock = new Mock<IProduct>();
mock.SetupProperty(p => p.Name);  // OK
```

### 2. Strict Mode Gereksiz Kullan?m
```csharp
// ? KÖTÜ: Her yerde strict
var mock = new Mock<IRepo>(MockBehavior.Strict);

// ? ?Y?: Sadece gerekti?inde strict
var mock = new Mock<IRepo>(); // Loose varsay?lan
```

### 3. Over-Verification
```csharp
// ? KÖTÜ: Her ?eyi verify et
mock.Verify(x => x.Method1(), Times.Once);
mock.Verify(x => x.Method2(), Times.Once);
mock.Verify(x => x.Method3(), Times.Once);

// ? ?Y?: Sadece önemli olan? verify et
mock.Verify(x => x.SaveAsync(), Times.Once);
```

## ?? Özet ?statistikler

- **Toplam Test**: 40
- **Toplam Kategori**: 21
- **Kapsanan Özellik**: 40+
- **Dokümantasyon Sat?r?**: 1000+
- **Kod Örne?i**: 100+

## ?? Ö?renme Yolu

### Ba?lang?ç Seviye (Feature 01-11)
1. Mock olu?turma
2. Setup metodlar?
3. Returns ve ReturnsAsync
4. Temel verify

### Orta Seviye (Feature 12-25)
1. Callback kullan?m?
2. Times ile verify
3. Property i?lemleri
4. Recursive mocks

### ?leri Seviye (Feature 26-40)
1. MockRepository
2. LINQ to Mocks
3. InSequence
4. Custom matchers

## ?? Kaynaklar

- ?? [Moq GitHub](https://github.com/moq/moq4)
- ?? [Moq Quickstart](https://github.com/moq/moq4/wiki/Quickstart)
- ?? [Unit Testing Best Practices](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)
- ?? [Martin Fowler - Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html)

## ?? Sonuç

Bu kapsaml? Moq rehberi ile:

? Moq'un tüm özelliklerini ö?rendiniz
? 40 farkl? kullan?m senaryosu gördünüz
? Best practices'leri ö?rendiniz
? Yayg?n hatalar? nas?l önleyece?inizi ö?rendiniz

**Önemli:** Mock'lar güçlü araçlard?r ama a??r? kullan?m test kalitesini dü?ürür. Mock'lar? ak?ll?ca kullan?n!

---

**Happy Mocking!** ???

## ?? Notlar

- Tüm örnekler .NET 10 ile test edilmi?tir
- xUnit test framework kullan?lm??t?r
- Tüm testler ba?ar?yla çal??maktad?r
- Dokümantasyon Türkçe ve ?ngilizce aç?klamal?d?r

---

*Son Güncelleme: 2025*
