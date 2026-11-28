# Modül 12 — Clean Architecture (Zengin Domain Modeli)

**Projeler:** `M12.Clean.Domain` · `M12.Clean.Application` · `M12.Clean.Infrastructure` · `M12.Clean.Api`
· `M12.Clean.Unit.Tests` · `M12.Clean.Integration.Tests`
**Test sayısı:** 27 (21 unit + 6 integration)

```bash
dotnet test Modules/Modul12-CleanArchitecture/M12.Clean.Unit.Tests
dotnet test Modules/Modul12-CleanArchitecture/M12.Clean.Integration.Tests
```

> İş kuralları Modül 11 ile **birebir aynı** (K1–K5). Fark yalnızca kuralların nerede yaşadığı.

## Katmanlar

```
Api ──► Infrastructure ──► Application ──► Domain
 (composition root)   (EF Core, portların     (kullanım       (zengin model,
                       uygulamaları)            senaryoları,     hiçbir bağımlılık yok)
                                                portlar)
```

- **Zengin model:** setter'lar `private`. Stok yalnızca `Product.DecreaseStock` ile düşer;
  sipariş yalnızca `Order.Place` ile oluşur, `Order.Cancel` ile iptal edilir.
- **İnce handler'lar:** `PlaceOrderHandler` yükler → `Order.Place` çağırır → kaydeder → bildirir. İçinde `if` yok.
- **Saat parametre:** domain `DateTimeOffset now` alır; Application `TimeProvider`'dan okur.

## Kural → kod → test

| Kural | Kod | Unit test |
|---|---|---|
| K1 | `Order.Place`, `OrderLine` constructor | `03-OrderPlaceTests` |
| K2 | `Product.DecreaseStock` / `IncreaseStock` | `01-ProductTests`, `03-OrderPlaceTests` |
| K3–K4 | `PricingPolicy.Calculate` (saf fonksiyon) | `02-PricingPolicyTests` (tek Theory tablosu) |
| K5 | `Order.Cancel(now, products)` | `04-OrderCancelTests` (tam 24. saat dahil) |

## Modül 11 ile karşılaştırma

| | Modül 11 (katmanlı + anemik) | Modül 12 (clean + zengin) |
|---|---|---|
| K3 testi için kurulum | 6 bağımlılık + 2 stub | `PricingPolicy.Calculate(800, true)` |
| Mock kütüphanesi | Moq zorunlu | Unit testlerde **yok** |
| 24 saat sınırı | Test edilemez (`DateTime.UtcNow`) | Dakikası dakikasına (`PlacedAt.AddHours(24)`) |
| Integration testte zaman | DB'ye elle eski tarih | `FakeTimeProvider.Advance` |
| Yeni bağımlılık eklenince | Her unit test kırılır | Domain testleri etkilenmez |
| Unit test projesinin referansı | Service (+ Core) | Yalnızca Domain |

**Bedeli:** zengin modeli EF Core ile eşlemek (private setter, `_lines` backing field, owned type)
ekstra iş ister ve hata bu eşlemede saklanabilir. `03-OrderPersistenceTests` tam olarak bunu yakalar:
unit testler yeşilken veri yazılıp okunamıyorsa bu test kırmızı olur.

## Dosya sırası

| Proje | Dosyalar |
|---|---|
| Domain | `Common/01` → `Products/02` → `Customers/03` → `Orders/04–07` |
| Application | `Abstractions/01–05` → `Common/06` → `Orders/07–10` → `11-DependencyInjection` |
| Infrastructure | `Persistence/01` → `Repositories/02–04` → `Persistence/05` → `Services/06` → `Persistence/07` → `08-DependencyInjection` |
| Api | `Endpoints/01-OrderEndpoints` → `02-AppExceptionHandler` → `Program.cs` |
| Unit.Tests | `01-ProductTests` → `02-PricingPolicyTests` → `03-OrderPlaceTests` → `04-OrderCancelTests` |
| Integration.Tests | `Infrastructure/01-CleanApiFactory` → `02-OrdersApiTests` → `03-OrderPersistenceTests` |

## Sınıfta sorulacak sorular

1. Handler'lar için neden unit test yazmadık? Hangi durumda yazardınız?
2. `Order.Place` stoğu düşürüyor. Bu, aggregate sınırını aşmak mı? `Product` ayrı bir aggregate olsaydı ne değişirdi?
3. `04-OrderCancelTests`'teki "tam 24. saat" testini Modül 11'de nasıl yazardınız?
4. Integration test sayısı Modül 11'dekinden neden fazla değil?
5. `OrderPersistenceTests` olmasaydı hangi hata üretime kadar fark edilmeden gidebilirdi?
