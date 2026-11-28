# Modül 05 — Test Edilebilir Tasarım ve Moq ile Mock'lama

**Projeler:** `M05.TestableDesign` · `M05.TestableDesign.Tests`

```bash
dotnet test Modules/Modul05-TestEdilebilirTasarimVeMoq/M05.TestableDesign.Tests
```

## Konu → dosya eşlemesi

| Konu | Dosya |
|---|---|
| Bağımlılıklar test maliyetini belirler | `Legacy/01-HardToTestPriceService.cs` (kötü) ↔ `02-TestablePriceService.cs` (iyi) |
| Soyutlama + DI | `06-CheckoutService.cs` constructor'ı |
| TimeProvider | `01-TimeProviderTests.cs` |
| Test verisini bilinçli kur | `Builders/02-CouponBuilder.cs` |
| AutoFixture ve Bogus | `03-TestDataGenerationTests.cs` |
| Moq: oluştur / yapılandır | `04-MoqBasicsTests.cs` |
| Moq: Verify ve çağrı sayıları | `05-MoqVerifyTests.cs` |
| **Moq metot rehberi** (her metoda basit örnek) | `MoqOrnekleri/` klasörü: Returns, It.*, Throws, Callback, SetupSequence, Verify, Property, out/event, Strict/CallBase |

## Moq hızlı referansı

```csharp
var gw = new Mock<IPaymentGateway>();                    // oluştur
gw.Setup(x => x.AuthorizeAsync(It.IsAny<Money>(), It.IsAny<CancellationToken>()))
  .ReturnsAsync(Authorization.Approve("AUTH-1"));        // yapılandır
var sut = new CheckoutService(gw.Object, ...);           // enjekte et
gw.Verify(x => x.CaptureAsync("AUTH-1", It.IsAny<Money>(), It.IsAny<CancellationToken>()),
          Times.Once);                                   // doğrula
```

| İhtiyaç | API |
|---|---|
| Herhangi bir değer | `It.IsAny<T>()` |
| Anlamlı kısıt | `It.Is<T>(x => x.Amount == 900m)` |
| Tek satırlık dummy | `Mock.Of<T>()` |

## Sınıfta sorulacak sorular

1. `MoqBasicsTests.PayAsync_WithValidCoupon_AuthorizesDiscountedAmount` testinde
   `It.Is<Money>(m => m.Amount == 900m)` yerine `It.IsAny<Money>()` yazsak ne olurdu?
2. `TestDataGenerationTests` içinde Bogus'a neden `UseSeed(...)` veriliyor?
