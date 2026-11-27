# Modül 04 — Test Double Türleri

**Projeler:** `M04.TestDoubles` · `M04.TestDoubles.Tests`
**Test sayısı:** 10

```bash
dotnet test Modules/Modul04-TestDoubleTurleri/M04.TestDoubles.Tests
```

> **Bu modülde bilinçli olarak hiçbir mock kütüphanesi kullanılmıyor.**
> Beş double türünün hepsi **elle yazıldı** (`Tests/Doubles/` klasörü).
> Amaç: Modül 05'te Moq'u gördüğünüzde onun *ne ürettiğini* zaten biliyor olmanız.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Test double'lar işbirlikçileri kontrol eder | `06-OrderService.cs` (4 farklı sınır) |
| 02 · Dummy ve Stub | `Doubles/01-DummyAuditLog.cs`, `Doubles/02-StubInventory.cs`, `03-DummyAndStubTests.cs` |
| 03 · Fake ve Spy | `Doubles/04-FakeInventory.cs`, `Doubles/05-SpyEmailSender.cs`, `06-FakeAndSpyTests.cs` |
| 04 · Mock giden etkileşimi doğrular | `Doubles/07-MockEmailSender.cs`, `08-MockTests.cs` |
| 05 · Durum / çıktı / davranış doğrulaması | `09-StateVsBehaviourTests.cs` |
| 06 · En hafif double'ı seç | Aşağıdaki karar tablosu |

## Karar tablosu

| Durum | Double | Neden |
|---|---|---|
| Bağımlılık **hiç kullanılmıyor** | **Dummy** | Sadece parametreyi doldurur |
| Senaryonun **girdisini** kurmak gerek | **Stub** | Sorguya hazır cevap verir |
| **Durum** değişimi senaryonun parçası | **Fake** | Basitleştirilmiş ama çalışan uygulama |
| Ne olduğunu **kaydedip sonra bakmak** | **Spy** | AAA akışını bozmaz |
| Gözlemlenemeyen **giden etki** | **Mock** | Beklentiyi kendisi doğrular |

## Öne çıkan an: Fake vs Stub

`FakeAndSpyTests.Place_Twice_SecondOrderFails_BecauseFakeActuallyDecrementsStock`
testi **Stub ile yazılamaz** — çünkü stub `Reserve()` çağrısını sessizce yutar.
Fake ise stoğu gerçekten azaltır, bu yüzden "ikinci sipariş reddedilir" senaryosu kurulabilir.

Bu, "en hafif double'ı seç" kuralının sınırını gösterir: **senaryo durum gerektiriyorsa
stub yetmez.**

## Sınıfta sorulacak sorular

1. `IAuditLog` bu testlerde neden Dummy? Hangi testte Spy olurdu?
2. `SpyEmailSender` ile `MockEmailSender` aynı işi yapıyor gibi görünüyor.
   Fark nerede? (Cevap: beklenti **ne zaman** ifade ediliyor — önce mi, sonra mı.)
3. `StateVsBehaviourTests.Place_VerifiedThreeWays` içinde üç assert var.
   Hangisi refactoring'e en dayanıklı, hangisi en kırılgan?
4. `OrderService.Total` testinde neden **hiç double yok**? Bu bize tasarım hakkında ne söylüyor?
