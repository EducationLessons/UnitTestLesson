# NLayer.Service.Tests - Proje Yapısı

Bu test projesi, unit testing ve test double kavramlarını öğrenmek için organize edilmiş kapsamlı bir örnekler koleksiyonudur.

## 📁 Klasör Yapısı

```
NLayer.Service.Tests/
│
├── UnitTests/                          # Gerçek unit testler
│   └── Services/                       # Service katmanı testleri
│       └── TemperatureConverterServiceTests.cs  (13 test)
│
├── TestDoubles/                        # Test Double örnekleri
│   ├── Moq/                           # Moq framework ile örnekler
│   │   ├── DummyObjectExampleTests.cs (2 test)
│   │   ├── StubExampleTests.cs        (4 test)
│   │   ├── SpyExampleTests.cs         (5 test)
│   │   └── MockExampleTests.cs        (7 test)
│   │
│   └── Manual/                        # Manuel implementasyonlar
│       ├── ManualStubExampleTests.cs  (4 test)
│       ├── ManualSpyExampleTests.cs   (7 test)
│       └── ManualMockExampleTests.cs  (7 test)
│
├── MoqFeatures/                       # Moq kütüphanesi özellikleri
│   └── MoqComprehensiveFeatureTests.cs (40 test)
│
└── Documentation/                     # Dokümantasyon dosyaları
    ├── TEST_DOUBLES_README.md         # Test doubles genel rehber
    ├── MANUAL_TEST_DOUBLES_README.md  # Manuel implementasyon rehberi
    ├── MOQ_COMPREHENSIVE_GUIDE.md     # Moq kapsamlı rehber
    ├── MOQ_FEATURES_SUMMARY.md        # Moq özellikleri özeti
    └── SUMMARY.md                     # Genel özet
```

## 📊 Test İstatistikleri

| Kategori | Test Sayısı | Açıklama |
|----------|-------------|----------|
| **Unit Tests** | 13 | Gerçek servis testleri |
| **Moq Test Doubles** | 18 | Moq ile test double örnekleri |
| **Manual Test Doubles** | 18 | Manuel implementasyonlar |
| **Moq Features** | 40 | Moq özellik gösterimleri |
| **TOPLAM** | **89** | |

## 🎯 Klasör Açıklamaları

### 1. UnitTests/
Gerçek uygulama kodu için yazılmış unit testler.

**İçerik:**
- `Services/`: Service layer testleri
  - `TemperatureConverterServiceTests.cs`: Fahrenheit-Celsius dönüştürme servisi testleri

**Ne zaman kullanılır:**
- Gerçek business logic testi
- Service metodlarının doğruluğunu test etme
- Integration test olmayan, sadece unit test

### 2. TestDoubles/
Test double kavramlarını öğrenmek için örnekler.

#### 2.1 TestDoubles/Moq/
Moq framework kullanarak test double örnekleri.

**Dosyalar:**
- `DummyObjectExampleTests.cs`: Dummy object kavramı
- `StubExampleTests.cs`: Stub kavramı
- `SpyExampleTests.cs`: Spy kavramı
- `MockExampleTests.cs`: Mock kavramı

**Ne öğrenilir:**
- Moq ile nasıl mock oluşturulur
- Setup ve Verify kullanımı
- Test double'lar arası farklar

#### 2.2 TestDoubles/Manual/
Framework kullanmadan manuel test double implementasyonları.

**Dosyalar:**
- `ManualStubExampleTests.cs`: Manuel stub implementasyonu
- `ManualSpyExampleTests.cs`: Manuel spy implementasyonu
- `ManualMockExampleTests.cs`: Manuel mock implementasyonu

**Ne öğrenilir:**
- Test double'ların nasıl çalıştığı
- Framework arkasındaki mantık
- Kendi test double'larınızı nasıl yazarsınız

### 3. MoqFeatures/
Moq kütüphanesinin tüm özelliklerini gösteren kapsamlı test koleksiyonu.

**Dosyalar:**
- `MoqComprehensiveFeatureTests.cs`: 40 farklı Moq özelliği

**Kapsanan Konular:**
1. Mock oluşturma (Loose/Strict)
2. Setup metodları (It.IsAny, It.Is, It.IsInRange, vb.)
3. Returns çeşitleri
4. Callback kullanımı
5. Verify teknikleri
6. Property işlemleri
7. İleri seviye özellikler

### 4. Documentation/
Tüm dokümantasyon dosyaları.

**Dosyalar:**
- `TEST_DOUBLES_README.md`: Test doubles genel bakış (İngilizce)
- `MANUAL_TEST_DOUBLES_README.md`: Manuel implementasyon rehberi (Türkçe)
- `MOQ_COMPREHENSIVE_GUIDE.md`: Moq kapsamlı rehber (Türkçe, 1000+ satır)
- `MOQ_FEATURES_SUMMARY.md`: Moq özellikleri özeti
- `SUMMARY.md`: Genel proje özeti

## 🚀 Testleri Çalıştırma

### Tüm Testler
```bash
dotnet test NLayer.Service.Tests
```

### Kategoriye Göre

#### Unit Testler
```bash
dotnet test --filter "FullyQualifiedName~UnitTests"
# veya
dotnet test --filter "FullyQualifiedName~TemperatureConverterServiceTests"
```

#### Moq Test Doubles
```bash
dotnet test --filter "FullyQualifiedName~TestDoubles.Moq"
# veya
dotnet test --filter "FullyQualifiedName~DummyObjectExampleTests|FullyQualifiedName~StubExampleTests|FullyQualifiedName~SpyExampleTests|FullyQualifiedName~MockExampleTests"
```

#### Manual Test Doubles
```bash
dotnet test --filter "FullyQualifiedName~TestDoubles.Manual"
# veya
dotnet test --filter "FullyQualifiedName~ManualStubExampleTests|FullyQualifiedName~ManualSpyExampleTests|FullyQualifiedName~ManualMockExampleTests"
```

#### Moq Features
```bash
dotnet test --filter "FullyQualifiedName~MoqFeatures"
# veya
dotnet test --filter "FullyQualifiedName~MoqComprehensiveFeatureTests"
```

#### Belirli Test Double Türü
```bash
# Sadece Stub örnekleri
dotnet test --filter "FullyQualifiedName~Stub"

# Sadece Spy örnekleri
dotnet test --filter "FullyQualifiedName~Spy"

# Sadece Mock örnekleri
dotnet test --filter "FullyQualifiedName~Mock"
```

## 📚 Öğrenme Yolu

### Başlangıç (Yeni başlayanlar için)

1. **Test Doubles nedir?**
   - 📖 Okuyun: `Documentation/TEST_DOUBLES_README.md`
   - 🧪 Çalıştırın: `TestDoubles/Moq/` klasöründeki testleri

2. **Moq Temelleri**
   - 📖 Okuyun: `Documentation/MOQ_COMPREHENSIVE_GUIDE.md` (İlk 5 bölüm)
   - 🧪 Çalıştırın: `MoqFeatures/MoqComprehensiveFeatureTests.cs` (Feature 01-10)

3. **Unit Test Yazma**
   - 📖 Okuyun: `UnitTests/Services/TemperatureConverterServiceTests.cs` içindeki açıklamaları
   - 🧪 Kendi testlerinizi yazın

### Orta Seviye

1. **Manuel Implementasyonlar**
   - 📖 Okuyun: `Documentation/MANUAL_TEST_DOUBLES_README.md`
   - 🧪 İnceleyin: `TestDoubles/Manual/` klasöründeki implementasyonları
   - 💡 Kendi manuel test double'larınızı yazın

2. **İleri Moq Özellikleri**
   - 📖 Okuyun: `Documentation/MOQ_COMPREHENSIVE_GUIDE.md` (Tüm bölümler)
   - 🧪 Çalıştırın: `MoqFeatures/MoqComprehensiveFeatureTests.cs` (Feature 11-40)

### İleri Seviye

1. **Test Double Seçimi**
   - Dummy vs Stub vs Spy vs Mock farkını anlayın
   - Ne zaman hangisini kullanacağınızı öğrenin
   - Best practices uygulayın

2. **Gerçek Proje Uygulaması**
   - Kendi service'leriniz için test yazın
   - Doğru test double'ı seçin
   - Mock'ları minimize edin

## 🎓 Test Double Hızlı Referans

### Ne Zaman Hangisi?

| Test Double | Kullanım Amacı | Örnek Dosya |
|------------|----------------|-------------|
| **Dummy** | Parametre doldurmak için | `DummyObjectExampleTests.cs` |
| **Stub** | Sabit veri sağlamak için | `StubExampleTests.cs` |
| **Spy** | Çağrıları kaydetmek için | `SpyExampleTests.cs` |
| **Mock** | Davranışı doğrulamak için | `MockExampleTests.cs` |

### Moq vs Manuel

| Özellik | Moq | Manuel |
|---------|-----|--------|
| **Hız** | Hızlı | Yavaş |
| **Öğrenme** | Framework bağımlı | Derinlemesine |
| **Bakım** | Kolay | Zor |
| **Önerim** | Production | Öğrenme |

## 💡 Best Practices

### ✅ Yapılması Gerekenler

1. **Anlamlı test isimleri**
   ```csharp
   [Fact]
   public void GetByIdAsync_WhenProductExists_ShouldReturnProduct()
   ```

2. **AAA Pattern (Arrange-Act-Assert)**
   ```csharp
   // Arrange
   var mock = new Mock<IRepository>();
   
   // Act
   var result = service.GetById(1);
   
   // Assert
   Assert.NotNull(result);
   ```

3. **Bir test bir şeyi test etmeli**

4. **Test'ler bağımsız olmalı**

### ❌ Yapılmaması Gerekenler

1. ❌ Over-mocking
2. ❌ Test'lerde business logic
3. ❌ Private metodları test etme
4. ❌ Test'ler arası bağımlılık

## 📖 Daha Fazla Bilgi

- 🌐 [Moq GitHub](https://github.com/moq/moq4)
- 📚 [xUnit Documentation](https://xunit.net/)
- 📝 [Martin Fowler - Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html)

## 🎯 Sonuç

Bu proje yapısı, unit testing ve test doubles konusunda:

✅ Temel kavramları öğrenmenizi
✅ Pratik yapmanızı
✅ İleri seviye teknikleri keşfetmenizi
✅ Best practices uygulamanızı

sağlar.

---

**Happy Testing!** 🧪✨

*Son Güncelleme: 2025*
