# Modül 11 — Klasik Katmanlı Mimari (Anemik Model)

**Projeler:** `M11.Layered.Core` · `M11.Layered.Repository` · `M11.Layered.Service` · `M11.Layered.API`
· `M11.Layered.Unit.Tests` · `M11.Layered.Integration.Tests`
**Test sayısı:** 16 (11 unit + 5 integration)

```bash
dotnet test Modules/Modul11-KlasikKatmanliMimari/M11.Layered.Unit.Tests
dotnet test Modules/Modul11-KlasikKatmanliMimari/M11.Layered.Integration.Tests
```

> Aynı iş Modül 12'de Clean Architecture + zengin model ile yazıldı.
> İki modülü **yan yana** açıp aynı kuralın testlerini karşılaştırın.

## İş (iki modülde de aynı)

Sipariş ver / iptal et:

| # | Kural |
|---|---|
| K1 | Sipariş en az bir satır içerir; her satırın adedi 1–10 arasındadır |
| K2 | Stok yetmiyorsa sipariş reddedilir; sipariş verilince stok düşer |
| K3 | VIP müşteri %10 indirim alır |
| K4 | İndirim sonrası tutar 500 TL ve üzerindeyse kargo bedava, değilse 50 TL |
| K5 | Sipariş yalnızca `Pending` iken ve 24 saat içinde iptal edilebilir; iptalde stok geri eklenir |

## Katmanlar

```
API ──► Service ──► Core ◄── Repository
        (TÜM iş     (anemik varlıklar,
         mantığı)    DTO'lar, arayüzler)
```

- **Anemik model:** `Product`, `Customer`, `Order`, `OrderLine` yalnızca `{ get; set; }` taşır.
  `product.Stock = -5` yazmayı engelleyen hiçbir şey yok.
- **Şişman servis:** K1–K5'in tamamı `M11.Layered.Service/01-OrderService.cs` içinde.
- **Gizli bağımlılık:** K5 doğrudan `DateTime.UtcNow` okur.

## Unit test neden zor?

| Sorun | Nerede görülür |
|---|---|
| Basit bir yüzde hesabı (K3) için **6 bağımlılık** kurulur | `01-OrderServicePlaceOrderTests.cs` constructor |
| Kurallar veri erişimi + bildirim + log ile iç içe; tek kural izole edilemez | Her `PlaceOrder_*` testi |
| Testler sonucu değil iç adımları doğrular (`Update` çağrıldı mı?) | `PlaceOrder_DecreasesStock_AndUpdatesProduct` |
| Servise yeni bağımlılık eklenince **her test** derlenmez olur | Her iki test sınıfının constructor'ı |
| "Tam 24. saat" sınırı test edilemez; gerçek saate bağlı | `02-OrderServiceCancelOrderTests.cs` |
| Integration testte saati ileri saramayız; veritabanına elle eski tarih yazılır | `02-OrdersApiTests.CancelOrder_AfterTwentyFourHours_ReturnsBadRequest` |

## Dosya sırası

| Proje | Dosyalar |
|---|---|
| Core | `Entities/01–05` → `Dtos/06` → `Repositories/07–10` → `Services/11–12` → `Exceptions/13–14` |
| Repository | `01-AppDbContext` → `Repositories/02–04` → `05-UnitOfWork` → `06-SeedData` |
| Service | `01-OrderService` → `02-LogNotificationService` |
| API | `Controllers/01-OrdersController` → `02-BusinessExceptionHandler` → `Program.cs` |
| Unit.Tests | `01-OrderServicePlaceOrderTests` → `02-OrderServiceCancelOrderTests` |
| Integration.Tests | `Infrastructure/01-LayeredApiFactory` → `02-OrdersApiTests` |

## Sınıfta sorulacak sorular

1. `PlaceOrder_ForVipCustomer_AppliesTenPercentDiscount` testinde gerçekten kaç satır **indirim** ile ilgili?
2. `OrderService`'e `IAuditLog` eklemek isteseniz kaç test dosyası değişir?
3. `PlaceOrder_WithInvalidQuantity_Throws` neden hiç mock kurmadan geçiyor? Servisteki satır sırası değişirse ne olur?
4. Integration testte siparişi doğrudan veritabanına yazmak hangi riski taşıyor?
5. Bu kodda en değerli test hangisi: unit mi, integration mı? Neden?
