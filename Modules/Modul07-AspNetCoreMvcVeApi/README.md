# Modül 07 — ASP.NET Core MVC ve API Testleri

**Projeler:** `M07.WebApp` · `M07.WebApp.Tests`
**Test sayısı:** 53

```bash
dotnet test Modules/Modul07-AspNetCoreMvcVeApi/M07.WebApp.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · MVC testlerini sorumluluğa göre yapılandır | `Controllers/05-ProductsController.cs` (ince controller) |
| 02 · Aksiyonları senaryoya göre test et | `02-MvcControllerTests.cs` — Index, Details, Create, **Edit**, Delete |
| 03 · ActionResult sözleşmesi | `02-MvcControllerTests.cs` (ViewResult / RedirectToAction / NotFound) |
| 04 · ModelState ve doğrulama dalları | `03-ModelStateTests.cs` |
| 05 · FluentValidation doğrulayıcıları | `04-ValidatorTests.cs` |
| 06 · API CRUD sözleşmesi | `05-ApiControllerTests.cs` |
| 07 · Minimal API uç noktaları | `06-MinimalApiHandlerTests.cs` + `Endpoints/08-StockEndpoints.cs` |
| 08 · TempData ve ClaimsPrincipal | `01-TestContextFactory.cs`, `07-ClaimsPrincipalTests.cs` |
| 09 · İş kurallarını web'in altında test et | `08-BusinessRuleTests.cs` + `Domain/09-PricingRules.cs` |
| 10 · TDD döngüsü | `09-TddWalkthroughTests.cs` + `Domain/10-StockBadge.cs` |

## Edit: slayttaki dört yol tek aksiyonda

| Yol | Test | Beklenen sonuç |
|---|---|---|
| Başarı | `Edit_WhenSuccessful_UpdatesAndRedirectsToDetailsWithMessage` | `RedirectToAction(Details, id)` + `TempData["Success"]` |
| Kaynak yok | `Edit_WhenProductIsMissing_ReturnsNotFound_AndDoesNotUpdate` | `NotFound`, `UpdateAsync` hiç çağrılmaz |
| Geçersiz girdi | `Edit_WhenModelStateIsInvalid_ReturnsSameViewWithSubmittedModel` | Aynı `View`, **aynı** model nesnesi |
| İş kuralı ihlali | `Edit_WhenPriceIncreaseExceedsLimit_ReturnsViewWithPriceError` | `View` + `Price` alanında "%50'den fazla zam" hatası |

Bonus: `Edit_WhenProductIsDeletedBeforeSave_ReturnsNotFound` — okuma ile yazma arasında
ürün silinirse (eşzamanlılık) yine `NotFound`.

## Katman sorumlulukları

```
HTTP isteği
   │
   ├─ Controller   → yalnızca HTTP: bağlama, sonuç tipi, durum kodu   → MvcControllerTests
   ├─ Validator    → doğrulama kuralları                              → ValidatorTests
   ├─ PricingRules → iş kuralları (ASP.NET'e sıfır bağımlılık)        → BusinessRuleTests
   └─ Repository   → veri erişimi (unit testte taklit edilir)         → Modül 09
```

**Kural:** web katmanı testlerinizde kombinasyon patlaması yaşıyorsanız,
muhtemelen iş kuralı yanlış katmandadır.

## Sık karşılaşılan tuzaklar (kod içinde işaretlendi)

| Tuzak | Çözüm | Nerede |
|---|---|---|
| Unit testte model binding **çalışmaz**, ModelState boş gelir | Hatayı elle ekleyin | `03-ModelStateTests.cs` |
| `TempData` sağlayıcısı yoksa `NullReferenceException` | `TestContextFactory.CreateTempData()` | `01-TestContextFactory.cs` |
| `ClaimsIdentity`'ye `authenticationType` verilmezse `IsAuthenticated == false` | Kurucuya şema adı verin | `TestContextFactory.AuthenticatedUser` |
| `ActionResult<T>` içinde sonuç `result.Result`'tadır | `result.Result.Should().BeOfType<OkObjectResult>()` | `05-ApiControllerTests.cs` |

## Minimal API: hangi seviyede test?

`StockEndpoints.GetStockAsync` **adlandırılmış bir metot** olarak yazıldı. Böylece:

- **Unit test** → handler mantığı (`MinimalApiHandlerTests`), HttpContext gerekmez.
- **Entegrasyon testi** → routing, model binding, filtreler, middleware (**Modül 09**).

Lambda içine gömülmüş bir handler'ı unit test edemezsiniz — bu, tasarım tercihidir.

## TDD'yi canlı göstermek

`09-TddWalkthroughTests.cs` içindeki testler **yazıldıkları sırayla** duruyor.
Dersте `10-StockBadge.cs`'i silip testleri tek tek geri ekleyerek Red → Green → Refactor
döngüsünü canlandırabilirsiniz.

## Sınıfta sorulacak sorular

1. `ProductsController.Create` neden geçersiz modelde `View(request)` döndürüyor
   (yeni bir model değil)?
2. `ApiControllerTests` neden `repository.Verify(...)` çağrılarıyla dolu değil?
3. `AdminPanel` üç farklı sonuç döndürüyor: `Challenge`, `Forbid`, `View`.
   401 ile 403 arasındaki fark ne?
