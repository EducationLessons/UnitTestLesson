# Modül 08 — Katmanlı Mimarilerde ve DDD'de Test

**Projeler:** `M08.LayeredDdd` · `M08.LayeredDdd.Tests`
**Test sayısı:** 61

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
    Cqrs/          ICommand, ICommandHandler, ICommandPipelineBehavior, CommandDispatcher, ValidationBehavior
    Ports/         IOrderRepository, ICustomerDirectory, IDomainEventPublisher
    UseCases/      PlaceOrderHandler, PlaceOrderCommandValidator
    12-ApplicationServiceRegistration.cs  ← AddApplication() DI kayıtları
  Infrastructure/  ← teknoloji adaptörleri. Application'ı tanır.
```

> Gerçek projede bunlar **ayrı projeler** olur ve derleyici bağımlılık yönünü zorunlu kılar.
> Burada aynı kuralı **mimari testlerle** uyguluyoruz — bkz. `Architecture/08-ArchitectureTests.cs`.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Mimari, ilkeleri değil sınırları değiştirir | Yukarıdaki katman düzeni |
| 02 · Testleri katman ve kapsama göre organize et | `Tests/Domain/`, `Tests/Application/`, `Tests/Architecture/` |
| 03 · Alan testleri iş kararlarını korur | `Domain/02-EntityAndAggregateTests.cs` |
| 04 · Application testleri kullanım senaryolarını doğrular | `Application/04-PlaceOrderHandlerTests.cs` |
| 05 · CQRS/MediatR handler'ları | handler: `04-PlaceOrderHandlerTests.cs` (doğrudan `new`) · behavior: `Application/05-CommandPipelineTests.cs` · kayıt + pipeline: `Application/06-CommandPipelineIntegrationTests.cs` |
| 06 · Subcutaneous testler | `Application/07-SubcutaneousTests.cs` |
| 07 · Value object / Entity / Aggregate | `Domain/01-ValueObjectTests.cs`, `Domain/02-EntityAndAggregateTests.cs` |
| 08 · Değişmezler her işlemden sonra geçerli olmalı | `EntityAndAggregateTests` (aggregate bölümü) |
| 09 · Alan olayları ve alan servisleri | `Domain/03-DomainEventTests.cs` |
| 10 · Mimari testler | `Architecture/08-ArchitectureTests.cs` |

## CQRS: neden MediatR yok?

Slayt 78 MediatR handler'larından bahsediyor. **MediatR 13+ ticari lisanslıdır**; bu yüzden
burada aynı deseni **bağımlılıksız, elle** yazdık (`Application/Cqrs/`, ~100 satır).
MediatR ve benzeri kütüphaneler aynı deseni uygular, kavramlar birebir eşleşir:

| Bu repo | MediatR |
|---|---|
| `ICommand<TResult>` | `IRequest<TResponse>` |
| `ICommandHandler<TCommand, TResult>` | `IRequestHandler<,>` |
| `ICommandPipelineBehavior<,>` | `IPipelineBehavior<,>` |
| `ICommandDispatcher.SendAsync` | `IMediator.Send` |
| `services.AddApplication()` | `services.AddMediatR(...)` |

Test stratejisi, kütüphane hangisi olursa olsun **aynıdır**:

| Ne test ediliyor | Nasıl | Dosya |
|---|---|---|
| Handler (iş akışı) | Doğrudan `new`, DI yok | `04-PlaceOrderHandlerTests.cs` |
| Behavior (doğrulama) | Doğrudan `new`, sahte `next` delegesi | `05-CommandPipelineTests.cs` |
| Kayıtlar, behavior sırası, kısa devre | Gerçek `ServiceCollection` + `AddApplication()` | `06-CommandPipelineIntegrationTests.cs` |

`Behaviors_RunInRegistrationOrder_AroundTheHandler` bir **sıralama** doğrulaması yapar —
burada meşrudur, çünkü sıra test edilen davranışın kendisidir.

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

`ArchitectureTests` dokuz kuralı çalıştırılabilir hale getiriyor:

1. Domain → Application bağımlılığı **yok**
2. Domain → Infrastructure bağımlılığı **yok**
3. Application → Infrastructure bağımlılığı **yok**
4. Domain → EF Core / ASP.NET Core bağımlılığı **yok**
5. Alan olayları `sealed`
6. `Application/Ports` içindekiler arayüz
7. Domain → CQRS altyapısı / DI bağımlılığı **yok**
8. `Application/Cqrs` (genel altyapı) → `UseCases` bağımlılığı **yok**
9. Adı `Handler` ile biten sınıflar `Application/UseCases` içinde

Deneyin: `Domain/Entities/04-Order.cs`'e `using M08.LayeredDdd.Infrastructure;` ekleyin
ve `Order` sınıfına bu katmandan bir tip kullanan alan koyun (örn.
`private InMemoryOrderRepository? _repository;`), sonra testi çalıştırın — mimari ihlali
**derleme sonrası anında** yakalanır. Yalnızca `using` eklemek yetmez: NetArchTest
derlenmiş kodu okur ve kullanılmayan bir `using` derlenmiş koda hiç girmez.

## Sınıfta sorulacak sorular

1. `PlaceOrderHandler` neden alan istisnasını yakalayıp `PlaceOrderResult.Failure`'a
   çeviriyor? Web katmanı için bu ne kazandırır?
2. `HandleAsync_SavesBeforePublishing` testi bir **sıralama** doğrulaması yapıyor.
   Modül 05'te "sıralama doğrulaması kırılgandır" demiştik — burada neden meşru?
3. Subcutaneous test hangi noktada durur, tam E2E nerede başlar?
