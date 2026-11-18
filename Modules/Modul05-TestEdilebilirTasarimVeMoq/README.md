# Modül 05 — Test Edilebilir Tasarım ve Moq ile Mock'lama

**Projeler:** `M05.TestableDesign` · `M05.TestableDesign.Tests`
**Test sayısı:** 45

```bash
dotnet test Modules/Modul05-TestEdilebilirTasarimVeMoq/M05.TestableDesign.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Bağımlılıklar test maliyetini belirler | `Legacy/HardToTestPriceService.cs` (kötü) ↔ `TestablePriceService.cs` (iyi) |
| 02 · Soyutlama + DI = dikiş yeri | `CheckoutService.cs` constructor'ı |
| 03 · TimeProvider | `TimeProviderTests.cs` |
| 04 · Test verisini bilinçli kur | `Builders/CouponBuilder.cs` (Builder + Object Mother) |
| 05 · AutoFixture ve Bogus | `TestDataGenerationTests.cs` |
| 06 · Moq double oluştur/yapılandır | `MoqBasicsTests.cs` |
| 07 · Verify ve çağrı sayıları | `MoqVerifyTests.cs` |
| 08–09 · Throws / Callback / SetupSequence / async | `MoqAdvancedTests.cs` |
| 10 · ILogger doğrulaması | `LoggerVerificationTests.cs` + `Doubles/RecordingLogger.cs` |
| 11 · HttpClient'ı handler sınırında taklit et | `HttpBoundaryTests.cs` + `Doubles/StubHttpMessageHandler.cs` |
| 12 · NSubstitute alternatifi | `NSubstituteComparisonTests.cs` (aynı senaryo Moq ve NSubstitute ile yan yana, çalışan testler) |
| 13 · Aşırı mock'lama | `OverMockingTests.cs` |

## Modülün en önemli iki testi

**`TimeProviderTests.LegacyService_CannotBeTestedDeterministically`**
`HardToTestPriceService` içeriden `DateTime.UtcNow` ve `static Random` kullandığı için
yazabildiğimiz tek assert `BeInRange(75, 100)` — yani test neredeyse hiçbir şey korumuyor.
**Ders: testi yazamıyorsanız sorun testte değil, tasarımdadır.**

**`OverMockingTests`** — aynı davranışı iki testle doğruluyor:
- `GOOD_AssertsObservableOutcome` → sonuca bakar, refactoring'e dayanıklıdır.
- `BAD_OverSpecifiesEveryInternalInteraction` → her iç çağrıyı dondurur; kupon
  önbelleğe alınırsa **boş yere kırılır**.

> Filtre sorusu: *"Bu doğrulama kırılırsa kullanıcı için bir şey bozulmuş olur mu?"*
> Cevap hayırsa o doğrulamayı silin.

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
| Hata yolu | `.ThrowsAsync(new HttpRequestException(...))` |
| Argümanı yakala | `.Callback<Money, CancellationToken>((m, _) => captured = m)` |
| Sıralı yanıt | `.SetupSequence(...)` — **idareli!** |
| Zamanlamayı test kontrol etsin | `.Returns(tcs.Task)` |

## NSubstitute karşılığı

```csharp
var gw = Substitute.For<IPaymentGateway>();              // oluştur (.Object yok)
gw.AuthorizeAsync(Arg.Any<Money>(), Arg.Any<CancellationToken>())
  .Returns(Authorization.Approve("AUTH-1"));             // yapılandır
var sut = new CheckoutService(gw, ...);                  // enjekte et
await gw.Received(1).CaptureAsync("AUTH-1", Arg.Any<Money>(), Arg.Any<CancellationToken>());
await gw.DidNotReceive().CaptureAsync(Arg.Any<string>(), Arg.Any<Money>(), Arg.Any<CancellationToken>());
```

| Moq | NSubstitute |
|---|---|
| `It.IsAny<T>()` / `It.Is<T>(...)` | `Arg.Any<T>()` / `Arg.Is<T>(...)` |
| `.ThrowsAsync(ex)` | `.ThrowsAsync(ex)` (`using NSubstitute.ExceptionExtensions;`) |
| `Verify(..., Times.Once)` / `Times.Never` | `Received(1)` / `DidNotReceive()` |

> NSubstitute tuzağı: eşleştirici (`Arg.Any`) ile düz değeri aynı çağrıda karıştırmayın;
> opsiyonel `CancellationToken`'a da `Arg.Any<CancellationToken>()` verin.
| Tek satırlık dummy | `Mock.Of<T>()` |

## ILogger doğrulaması

`RecordingLogger<T>` (okunaklı) ve ham `Mock<ILogger<T>>` (çirkin ama çalışır)
karşılaştırması `LoggerVerificationTests` içinde. Doğrulanması gereken:
**LogLevel + EventId + yapılandırılmış özellikler.** Formatlanmış cümlenin tamamı **değil**.

## Sınıfta sorulacak sorular

1. `MoqBasicsTests.PayAsync_WithValidCoupon_AuthorizesDiscountedAmount` testinde
   `It.Is<Money>(m => m.Amount == 900m)` yerine `It.IsAny<Money>()` yazsak ne olurdu?
2. `MockBehavior.Strict` ne zaman yardımcı, ne zaman zararlı?
3. `HttpBoundaryTests` neden `HttpClient`'ı değil `HttpMessageHandler`'ı taklit ediyor?
4. `TestDataGenerationTests` içinde Bogus'a neden `UseSeed(...)` veriliyor?
