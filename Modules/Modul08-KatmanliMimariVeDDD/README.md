# Modül 08 — Katmanlı Mimarilerde ve DDD'de Test

**Projeler:** `M08.LayeredDdd` · `M08.LayeredDdd.Tests`
**Test sayısı:** 48

```bash
dotnet test Modules/Modul08-KatmanliMimariVeDDD/M08.LayeredDdd.Tests
```

## Katman düzeni

Bu modülde Onion mimarisi **klasör + namespace** ile temsil edilir:

```
M08.LayeredDdd/
  Domain/          ← iş kararları. Hiçbir şeye bağımlı DEĞİL.
    ValueObjects/  Money, CustomerId, OrderId
    Entities/      Order (aggregate root)
    Events/        OrderPlaced, OrderCancelled
    Services/      ShippingDiscountService
  Application/     ← kullanım senaryoları. Yalnızca Domain'e bağımlı.
    Ports/         IOrderRepository, ICustomerDirectory, IDomainEventPublisher
    UseCases/      PlaceOrderHandler
  Infrastructure/  ← teknoloji adaptörleri. Application'ı tanır.
```

> Gerçek projede bunlar **ayrı projeler** olur ve derleyici bağımlılık yönünü zorunlu kılar.
> Burada aynı kuralı **mimari testlerle** uyguluyoruz — bkz. `Architecture/ArchitectureTests.cs`.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Mimari, ilkeleri değil sınırları değiştirir | Yukarıdaki katman düzeni |
| 02 · Testleri katman ve kapsama göre organize et | `Tests/Domain/`, `Tests/Application/`, `Tests/Architecture/` |
| 03 · Alan testleri iş kararlarını korur | `Domain/EntityAndAggregateTests.cs` |
| 04 · Application testleri kullanım senaryolarını doğrular | `Application/PlaceOrderHandlerTests.cs` |
| 05 · CQRS/MediatR handler'ları | aynı dosya (handler doğrudan `new`'lenir) |
| 06 · Subcutaneous testler | `Application/SubcutaneousTests.cs` |
| 07 · Value object / Entity / Aggregate | `Domain/ValueObjectTests.cs`, `Domain/EntityAndAggregateTests.cs` |
| 08 · Değişmezler her işlemden sonra geçerli olmalı | `EntityAndAggregateTests` (aggregate bölümü) |
| 09 · Alan olayları ve alan servisleri | `Domain/DomainEventTests.cs` |
| 10 · Mimari testler | `Architecture/ArchitectureTests.cs` |

## Üç tip, üç farklı test odağı

| Tip | Odak | Örnek test |
|---|---|---|
| **Value Object** (`Money`) | Yapısal eşitlik, doğrulama, değişmezlik | `TwoMoniesWithSameValues_AreEqual` |
| **Entity** (`Order`) | Kimlik, durum geçişleri | `TwoOrdersWithSameId_AreTheSameEntity_EvenWithDifferentContent` |
| **Aggregate** (`Order`) | Tutarlılık sınırındaki değişmezler | `AddLine_ExceedingMaxTotal_IsRejected_AndAggregateStaysConsistent` |

`Order`'ın dört değişmezi kodda numaralı olarak işaretlenmiştir; her birinin
karşılığında bir test vardır — hem **reddedildiğini** hem de reddedildikten sonra
**aggregate'in kirlenmediğini** doğrular.

## Alan olayları

| Soru | Test |
|---|---|
| Olay anlamlı veriyle mi yayınlandı? | `Place_RaisesOrderPlacedWithMeaningfulData` |
| Erken yayınlanıyor mu? | `AddLine_DoesNotRaiseAnyEvent`, `FailedPlace_DoesNotRaiseAnyEvent` |
| Mükerrer yayın var mı? | `Place_RaisesExactlyOneEvent_EvenAfterCancel`, `DequeueEvents_ClearsTheQueue` |

`OccurredAt` **dışarıdan** verildiği için olay zamanı deterministik olarak doğrulanabiliyor.

## Mimari testler

`ArchitectureTests` altı kuralı çalıştırılabilir hale getiriyor:

1. Domain → Application bağımlılığı **yok**
2. Domain → Infrastructure bağımlılığı **yok**
3. Application → Infrastructure bağımlılığı **yok**
4. Domain → EF Core / ASP.NET Core bağımlılığı **yok**
5. Alan olayları `sealed`
6. `Application/Ports` içindekiler arayüz

Deneyin: `Domain/Entities/Order.cs`'e `using M08.LayeredDdd.Infrastructure;` ekleyin
ve testi çalıştırın — mimari ihlali **derleme sonrası anında** yakalanır.

## Sınıfta sorulacak sorular

1. `PlaceOrderHandler` neden alan istisnasını yakalayıp `PlaceOrderResult.Failure`'a
   çeviriyor? Web katmanı için bu ne kazandırır?
2. `HandleAsync_SavesBeforePublishing` testi bir **sıralama** doğrulaması yapıyor.
   Modül 05'te "sıralama doğrulaması kırılgandır" demiştik — burada neden meşru?
3. Subcutaneous test hangi noktada durur, tam E2E nerede başlar?
