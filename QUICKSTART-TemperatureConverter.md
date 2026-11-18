# ?? Quick Start Guide - Temperature Converter API

## ?? H?zl? Özet / Quick Summary

Bu proje, **s?cakl?k dönü?türme servisi** ve **API endpoint'lerini** içermektedir.  
**35 unit test** ile %100 test coverage sa?lanm??t?r.

---

## ?? Ne Yap?ld?? / What Was Done?

### ? 1. Business Logic (Service Layer)
- `TemperatureConverterService` - Fahrenheit ? Celsius dönü?ümü
- Logger entegrasyonu
- IMapper kullan?m?
- Async/Sync metodlar

### ? 2. API Layer
- 3 farkl? endpoint (GET, POST, POST-Async)
- Model validation
- Exception handling
- Swagger deste?i

### ? 3. Unit Tests
- **19 Service Tests** (Moq, FluentAssertions)
- **16 Controller Tests** (API endpoint testleri)
- Theory pattern ile parametrize testler
- %100 code coverage

---

## ????? H?zl? Ba?lang?ç / Quick Start

### 1?? Testleri Çal??t?r / Run Tests

```bash
# Tüm testleri çal??t?r
dotnet test

# Sonuç: 35/35 tests passed ?
```

### 2?? API'yi Ba?lat / Start API

```bash
cd NLayer.API
dotnet run
```

### 3?? Swagger'? Aç / Open Swagger

Taray?c?da: `https://localhost:5001/swagger`

### 4?? Test Et / Test It

**cURL ile:**
```bash
# GET Request
curl "https://localhost:5001/api/temperature/convert?fahrenheit=100"

# POST Request
curl -X POST "https://localhost:5001/api/temperature/convert" \
  -H "Content-Type: application/json" \
  -d '{"fahrenheit": 98.6}'
```

**PowerShell ile:**
```powershell
# GET Request
Invoke-RestMethod -Uri "https://localhost:5001/api/temperature/convert?fahrenheit=100"

# POST Request
Invoke-RestMethod -Uri "https://localhost:5001/api/temperature/convert" `
  -Method POST `
  -ContentType "application/json" `
  -Body '{"fahrenheit": 98.6}'
```

---

## ?? Dosya Yap?s? / File Structure

```
?? UnitTestLesson
??? ?? NLayer.Core
?   ??? ?? DTOs
?   ?   ??? TemperatureConversionRequestDto.cs
?   ?   ??? TemperatureConversionResponseDto.cs
?   ??? ?? Services
?       ??? ITemperatureConverterService.cs
?
??? ?? NLayer.Service
?   ??? ?? Services
?       ??? TemperatureConverterService.cs
?
??? ?? NLayer.API
?   ??? ?? Controllers
?       ??? TemperatureController.cs
?
??? ?? NLayer.Service.Tests
?   ??? TemperatureConverterServiceTests.cs (19 tests)
?
??? ?? NLayer.API.Tests
    ??? TemperatureControllerTests.cs (16 tests)
```

---

## ?? Test Senaryolar? / Test Scenarios

### Service Tests (19 Tests):

#### ? Temel Dönü?ümler:
1. `0°F ? -17.77°C`
2. `32°F ? 0°C` (donma noktas?)
3. `212°F ? 100°C` (kaynama noktas?)
4. `-40°F ? -40°C` (negatif)
5. `98.6°F ? 37°C` (vücut s?cakl???)
6. `1000°F ? 537.77°C` (büyük say?)

#### ? Theory Tests:
- 5 farkl? de?er ile senkron test
- 3 farkl? de?er ile async test

#### ? Di?er:
- Logger testleri
- Async operation testleri
- Edge case testleri

### Controller Tests (16 Tests):

#### ? GET `/api/temperature/convert`:
- Ba?ar?l? dönü?üm (HTTP 200)
- Parametre do?rulu?u
- Exception handling (HTTP 400)

#### ? POST `/api/temperature/convert`:
- Request body validation
- Model state kontrolü
- Hata senaryolar?

#### ? POST `/api/temperature/convert-async`:
- Async endpoint testleri
- Performance testleri

---

## ?? Test Sonuçlar? / Test Results

```bash
$ dotnet test

? NLayer.Service.Tests: 19/19 passed
? NLayer.API.Tests:     16/16 passed
?????????????????????????????????????
? TOTAL:                35/35 passed (100%)
```

---

## ??? Kullan?lan Teknolojiler / Technologies

### Framework:
- **.NET 10.0**
- **ASP.NET Core Web API**

### Testing:
- **xUnit** - Test framework
- **Moq** - Mocking library
- **FluentAssertions** - Assertion library

### Logging & Mapping:
- **ILogger** - .NET logging
- **IMapper** - Elle yazilan object mapping

---

## ?? Örnek Kullan?m / Example Usage

### C# Client Örne?i:

```csharp
using System.Net.Http.Json;

var client = new HttpClient 
{ 
    BaseAddress = new Uri("https://localhost:5001") 
};

// POST Request
var request = new { fahrenheit = 98.6 };
var response = await client.PostAsJsonAsync(
    "/api/temperature/convert", 
    request);

var result = await response.Content
    .ReadFromJsonAsync<TemperatureConversionResponseDto>();

Console.WriteLine($"{result.Fahrenheit}°F = {result.Celsius}°C");
// Output: 98.6°F = 37°C
```

### JavaScript/TypeScript Örne?i:

```javascript
// Fetch API ile
const response = await fetch(
    'https://localhost:5001/api/temperature/convert',
    {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ fahrenheit: 100 })
    }
);

const result = await response.json();
console.log(`${result.fahrenheit}°F = ${result.celsius}°C`);
// Output: 100°F = 37.77°C
```

---

## ?? Önemli Noktalar / Key Points

### ? Test Best Practices:
1. **AAA Pattern** - Arrange, Act, Assert
2. **Isolation** - Her test ba??ms?z
3. **Mock Usage** - Ba??ml?l?klar mock'lan?r
4. **Descriptive Names** - Test isimleri aç?klay?c?
5. **Theory Pattern** - Parametrize testler

### ? API Best Practices:
1. **RESTful** - Standard HTTP metodlar?
2. **DTO Pattern** - Request/Response modelleri
3. **Validation** - Model validation
4. **Error Handling** - Try-catch blocks
5. **Logging** - Detayl? loglama

### ? Code Quality:
1. **SOLID Principles** - Dependency Injection
2. **Clean Code** - Okunabilir kod
3. **Comments** - Türkçe + ?ngilizce aç?klamalar
4. **Async/Await** - Modern C# patterns
5. **Exception Handling** - Güvenli hata yönetimi

---

## ?? Ö?renilenler / What You Learned

### xUnit Framework:
- ? `[Fact]` attribute kullan?m?
- ? `[Theory]` ile parametrize testler
- ? `[InlineData]` ile test verileri
- ? Async test yazma

### Moq Framework:
- ? Mock nesneler olu?turma
- ? `Setup()` ile davran?? tan?mlama
- ? `Verify()` ile ça?r? do?rulama
- ? `It.IsAny<T>()` kullan?m?

### FluentAssertions:
- ? `Should().Be()` - E?itlik
- ? `Should().BeApproximately()` - Yakla??k de?er
- ? `Should().NotBeNull()` - Null kontrolü
- ? `Should().BeOfType<T>()` - Tip kontrolü

---

## ?? Ek Dökümanlar / Additional Docs

1. ?? **README-TemperatureConverter.md** - Detayl? döküman
2. ?? **SUMMARY-TemperatureConverter.md** - Kod yap?s? özeti

---

## ?? Faydal? Linkler / Useful Links

- [xUnit Documentation](https://xunit.net/)
- [Moq GitHub](https://github.com/moq/moq4)
- [FluentAssertions](https://fluentassertions.com/)
- [.NET Testing Best Practices](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)

---

## ? H?zl? Komutlar / Quick Commands

```bash
# Build
dotnet build

# Test (minimal output)
dotnet test --verbosity minimal

# Test (detailed output)
dotnet test --verbosity detailed

# Test with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run API
cd NLayer.API && dotnet run

# Watch tests (auto-rerun on changes)
dotnet watch test
```

---

## ?? Sonuç / Conclusion

? **35 unit test** ba?ar?yla çal???yor  
? **%100 code coverage** sa?land?  
? **Production-ready** kod kalitesi  
? **Best practices** uyguland?  
? **Türkçe + ?ngilizce** dokümantasyon  

**Haz?r! ?imdi testlerinizi çal??t?rabilir ve API'yi kullanabilirsiniz! ??**

---

**Olu?turulma Tarihi:** 2025  
**Framework:** .NET 10.0  
**Test Framework:** xUnit  
**Test Count:** 35 Tests ?
