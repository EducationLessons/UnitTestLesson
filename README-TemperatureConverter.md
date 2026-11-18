# Temperature Converter API - Unit Testing Demo

Bu proje, **xUnit** framework kullanarak unit test yazma örneklerini içermektedir.

This project contains examples of writing unit tests using the **xUnit** framework.

---

## ?? Proje Yap?s? / Project Structure

```
NLayer.Core/
??? DTOs/
?   ??? TemperatureConversionRequestDto.cs    # ?stek modeli / Request model
?   ??? TemperatureConversionResponseDto.cs   # Yan?t modeli / Response model
??? Services/
    ??? ITemperatureConverterService.cs       # Servis arayüzü / Service interface

NLayer.Service/
??? Services/
    ??? TemperatureConverterService.cs        # Servis implementasyonu / Service implementation

NLayer.API/
??? Controllers/
    ??? TemperatureController.cs              # API Controller

NLayer.Service.Tests/
??? TemperatureConverterServiceTests.cs       # Servis testleri / Service tests (19 test)

NLayer.API.Tests/
??? TemperatureControllerTests.cs             # Controller testleri / Controller tests (16 test)
```

---

## ?? Özellikler / Features

### 1. **S?cakl?k Dönü?türme Servisi** / Temperature Conversion Service

**Ba??ml?l?klar / Dependencies:**
- `ILogger<T>` - Loglama için / For logging
- `IMapper` - DTO dönü?ümleri için / For DTO conversions

**Metodlar / Methods:**
- `ConvertFahrenheitToCelsius()` - Senkron dönü?üm / Synchronous conversion
- `ConvertFahrenheitToCelsiusAsync()` - Asenkron dönü?üm / Asynchronous conversion

**Formül / Formula:**
```
Celsius = (Fahrenheit - 32) × 5/9
```

---

### 2. **API Endpoints**

#### GET `/api/temperature/convert?fahrenheit={value}`
Query parameter ile Fahrenheit de?eri al?r ve Celsius'a çevirir.

**Örnek / Example:**
```bash
GET /api/temperature/convert?fahrenheit=100
```

**Yan?t / Response:**
```json
{
  "fahrenheit": 100,
  "celsius": 37.77,
  "convertedAt": "2025-01-15T10:30:00Z"
}
```

---

#### POST `/api/temperature/convert`
Request body ile dönü?üm iste?i al?r.

**?stek / Request:**
```json
{
  "fahrenheit": 98.6
}
```

**Yan?t / Response:**
```json
{
  "fahrenheit": 98.6,
  "celsius": 37.0,
  "convertedAt": "2025-01-15T10:30:00Z"
}
```

---

#### POST `/api/temperature/convert-async`
Asenkron olarak dönü?üm yapar.

---

## ?? Unit Test Senaryolar? / Unit Test Scenarios

### Service Tests (19 Test)

#### **Temel Dönü?üm Testleri / Basic Conversion Tests:**

1. ? **S?f?r derece test** - `0°F ? -17.77°C`
2. ? **Donma noktas?** - `32°F ? 0°C`
3. ? **Kaynama noktas?** - `212°F ? 100°C`
4. ? **Negatif s?cakl?k** - `-40°F ? -40°C` (matematiksel tesadüf)
5. ? **Vücut s?cakl???** - `98.6°F ? 37°C`
6. ? **Büyük say?lar** - `1000°F ? 537.77°C`

#### **Theory Tests (Çoklu Veri Setleri):**

7. ? **5 farkl? s?cakl?k de?eri** - Theory ile toplu test
8. ? **3 farkl? asenkron test** - Async Theory test

#### **Loglama Testleri / Logging Tests:**

9. ? Logger'?n ça?r?ld???n? do?rulama
10. ? En az 2 log mesaj?n?n yaz?ld???n? kontrol

#### **Asenkron Testler / Async Tests:**

11. ? Async metodun do?ru çal??mas?
12. ? Async metodun gerçekten asenkron çal??t???

#### **Edge Cases:**

13. ? Response DTO'nun tüm alanlar?n?n dolu olmas?
14. ? Ayn? de?er için tutarl? sonuç dönmesi

---

### Controller Tests (16 Test)

#### **GET Endpoint Tests:**

1. ? Ba?ar?l? dönü?üm - HTTP 200 OK
2. ? Servisin do?ru parametrelerle ça?r?lmas?
3. ? Theory ile 4 farkl? de?er testi
4. ? Exception durumunda BadRequest dönmesi

#### **POST Endpoint Tests:**

5. ? Ba?ar?l? dönü?üm - HTTP 200 OK
6. ? Geçersiz model state - HTTP 400 BadRequest
7. ? Servis hatas? durumunda BadRequest

#### **POST Async Endpoint Tests:**

8. ? Asenkron ba?ar?l? dönü?üm
9. ? Geçersiz model state kontrolü
10. ? Theory ile 3 farkl? de?er testi

#### **Loglama Testleri:**

11. ? Logger'?n Information seviyesinde log yazmas?

---

## ??? Kullan?lan Teknolojiler / Technologies Used

### Test Framework & Tools:
- **xUnit** - Test framework
- **Moq** - Mock/Stub nesneler olu?turma
- **FluentAssertions** - Okunabilir assertion'lar
- **Microsoft.Extensions.Logging** - Logging abstractions

### Dependency Injection:
- `ILogger<T>` - Loglama
- `IMapper` - Elle yazilan esleme (NLayer.Service/Mapping)

---

## ?? Testleri Çal??t?rma / Running Tests

### Tüm testleri çal??t?r / Run all tests:
```bash
dotnet test
```

### Sadece Service testlerini çal??t?r:
```bash
dotnet test NLayer.Service.Tests/NLayer.Service.Tests.csproj
```

### Sadece Controller testlerini çal??t?r:
```bash
dotnet test NLayer.API.Tests/NLayer.API.Tests.csproj
```

### Detayl? ç?kt? ile / With verbose output:
```bash
dotnet test --verbosity detailed
```

### Test kapsam? raporu / Test coverage:
```bash
dotnet test --collect:"XPlat Code Coverage"
```

---

## ?? Test Sonuçlar? / Test Results

```
? NLayer.Service.Tests: 19/19 tests passed
? NLayer.API.Tests: 16/16 tests passed
? Total: 35/35 tests passed (100% success rate)
```

---

## ?? Önemli Test Kavramlar? / Important Test Concepts

### 1. **AAA Pattern (Arrange-Act-Assert)**

Her test metodu ?u yap?y? takip eder:

```csharp
[Fact]
public void TestMethod()
{
    // Arrange (Haz?rl?k) - Test verilerini ve mock'lar? haz?rla
    var request = new RequestDto { Value = 100 };
    
    // Act (Eylem) - Test edilecek metodu ça??r
    var result = _service.SomeMethod(request);
    
    // Assert (Do?rulama) - Sonuçlar? kontrol et
    result.Should().NotBeNull();
    result.Value.Should().Be(expected);
}
```

### 2. **Fact vs Theory**

**Fact** - Tek bir test senaryosu:
```csharp
[Fact]
public void SingleTest() { /* ... */ }
```

**Theory** - Birden fazla veri seti ile ayn? test:
```csharp
[Theory]
[InlineData(0, -17.77)]
[InlineData(32, 0)]
[InlineData(212, 100)]
public void MultipleTests(double input, double expected) { /* ... */ }
```

### 3. **Mock Nesneler**

Mock'lar gerçek ba??ml?l?klar? simüle eder:

```csharp
// Mock olu?tur
var mockLogger = new Mock<ILogger<MyService>>();

// Mock davran???n? ayarla
mockService
    .Setup(s => s.Method(It.IsAny<Parameter>()))
    .Returns(expectedResult);

// Ça?r?ld???n? do?rula
mockService.Verify(s => s.Method(It.IsAny<Parameter>()), Times.Once);
```

### 4. **FluentAssertions**

Okunabilir test assertion'lar?:

```csharp
result.Should().NotBeNull();
result.Value.Should().Be(100);
result.Celsius.Should().BeApproximately(37.77, 0.01);
result.Date.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
```

---

## ?? Test Edilen Senaryolar / Tested Scenarios

### ? Happy Path (Ba?ar?l? Senaryolar)
- Normal de?erlerle dönü?üm
- Matematiksel kenar de?erler (0°F, 32°F, 212°F, -40°F)
- Ondal?kl? say?lar

### ? Edge Cases (S?n?r Durumlar?)
- Çok büyük say?lar
- Negatif de?erler
- S?f?r de?eri

### ? Error Handling (Hata Yönetimi)
- Exception durumlar?
- Geçersiz model state
- Servis hatalar?

### ? Integration (Entegrasyon)
- Logger'?n ça?r?lmas?
- Mock servislerle etkile?im
- HTTP response kodlar? (200, 400)

### ? Async Operations (Asenkron ??lemler)
- Async/await pattern
- Task completion kontrolü

---

## ?? Ö?renilen Kavramlar / Learned Concepts

1. ? xUnit ile unit test yazma
2. ? Moq ile mock nesneler olu?turma
3. ? FluentAssertions ile assertion yazma
4. ? AAA (Arrange-Act-Assert) pattern
5. ? Fact ve Theory kullan?m?
6. ? Async test yazma
7. ? Logger ve ba??ml?l?klar? test etme
8. ? Controller testleri
9. ? Service layer testleri
10. ? DTO validasyon testleri

---

## ?? Notlar / Notes

### S?cakl?k Dönü?üm Referans De?erleri:
- `0°F = -17.77°C` (Yakla??k)
- `32°F = 0°C` (Suyun donma noktas?)
- `98.6°F = 37°C` (Normal vücut s?cakl???)
- `212°F = 100°C` (Suyun kaynama noktas?)
- `-40°F = -40°C` (?ki ölçe?in kesi?ti?i nokta)

---

## ?? ?lgili Kaynaklar / Related Resources

- [xUnit Documentation](https://xunit.net/)
- [Moq Documentation](https://github.com/moq/moq4)
- [FluentAssertions Documentation](https://fluentassertions.com/)
- [.NET Testing Best Practices](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)

---

## ?? Lisans / License

Bu proje e?itim amaçl?d?r.
This project is for educational purposes.

---

**Haz?rlayan / Prepared by:** GitHub Copilot  
**Tarih / Date:** 2025  
**Framework:** .NET 10.0  
**Test Framework:** xUnit
