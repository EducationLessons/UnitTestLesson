# Modül 09 — Integration Testing

**Projeler:** `M09.IntegrationApi` · `M09.IntegrationApi.Tests` · `M09.IntegrationApi.E2E.Tests`
**Test sayısı:** 30 (27 entegrasyon + 3 uçtan uca)

```bash
# Entegrasyon testleri (hızlı, ~1 sn)
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.Tests

# Uçtan uca (E2E) Playwright testleri — ilk çalıştırmada Chromium indirilir (~150 MB, ~1 dk)
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.E2E.Tests

# Çözümün tamamında E2E HARİÇ her şey
dotnet test UnitTestLesson.sln --filter "Kapsam!=E2E"
```

> Docker gerekmez. Bu modül SQLite in-memory + WireMock.Net kullanır.
> Gerçek PostgreSQL için **Modül 10**.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Entegrasyon testi gerçek bir sınırı geçer | `04-HttpPipelineTests.cs` |
| 02 · Unit–integration sınırını tanımla | Aşağıdaki tablo |
| 03 · WebApplicationFactory | `Infrastructure/01-BooksApiFactory.cs` |
| 04 · Servisleri test ortamı için değiştir | aynı dosya (`ConfigureTestServices`) + `Infrastructure/02-TestAuthHandler.cs` |
| 05 · EF Core test altyapısını dürüstçe seç | `05-EfCoreProviderTests.cs` |
| 06 · Gerçek DbContext sorgu davranışı | aynı dosya |
| 07 · WireMock.Net ile dış API simülasyonu | `06-ExternalApiTests.cs` |
| 08 · Arka plan servislerini iki seviyede test et | `07-BackgroundServiceUnitTests.cs`, `08-BackgroundServiceIntegrationTests.cs` + `M09.IntegrationApi/Background/06-ReservationCleanup.cs` |
| 09 · Entegrasyon testlerini ayrı projede tut | `Infrastructure/03-ApiCollection.cs` + bu proje yapısı |
| 10 · Playwright ile uçtan uca testler | `M09.IntegrationApi.E2E.Tests/03-BookCatalogJourneyTests.cs` + `Infrastructure/01-BooksAppServer.cs` + `M09.IntegrationApi/wwwroot/index.html` |

## Unit mi, integration mı?

| Test ediyorsam… | Tür |
|---|---|
| Süreç içi saf mantık | **Unit** |
| Gerçek EF sağlayıcısı, dosya sistemi, HTTP host, broker | **Integration** |

> Riski açığa çıkarabilecek **en küçük** sınırı seçin.

## `BooksApiFactory` ne yapıyor?

```
Gerçek Program.cs başlangıç yolu çalışır  (DI, middleware, routing — hepsi gerçek)
         │
         ├─ Veritabanı  → SQLite in-memory ile DEĞİŞTİRİLİR
         ├─ Kur servisi → WireMock.Net sunucusuna YÖNLENDİRİLİR
         └─ Kimlik doğr.→ TestAuthHandler ile DEĞİŞTİRİLİR
```

**Üretim kodu hiç değişmez.** Tüm değişiklik test tarafındadır.

⚠️ **SQLite in-memory tuzağı:** bağlantı kapanırsa veritabanı silinir.
Bu yüzden `SqliteConnection` fabrika yaşadığı sürece **açık tutulur**.

## EF Core sağlayıcı karşılaştırması

`EfCoreProviderTests` bu farkı **kanıtlıyor**:

| Test | Sonuç |
|---|---|
| `InMemoryProvider_SilentlyIgnoresUniqueIndex` | Benzersiz indeks **uygulanmaz** → yanıltıcı yeşil test |
| `SqliteProvider_EnforcesUniqueIndex` | `DbUpdateException` atar → gerçek davranış |
| `SqliteProvider_SupportsTransactionsAndRollback` | Transaction gerçekten çalışır |
| `SqliteProvider_EnforcesMaxLength` | **Uygulamaz** → SQLite'ın da sınırı var (Modül 10'a köprü) |

| Seçenek | Hız | Sadakat | Ne zaman |
|---|---|---|---|
| EF InMemory | ⚡⚡⚡ | ❌ ilişkisel değil | Veritabanı davranışı **testinde kullanmayın** |
| SQLite in-memory | ⚡⚡ | ⚠️ ilişkisel ama sağlayıcı farkları var | Hızlı entegrasyon testleri |
| Üretim veritabanı (Testcontainers) | ⚡ | ✅ en yüksek | Sorgu/migration sadakati kritikse |

## Arka plan servisi (Konu 08)

Döngü **ince**, iş **ayrı**:

```
ReservationCleanupService  (BackgroundService: PeriodicTimer + scope açma)
         │ her Interval'da
         ▼
IReservationCleaner → ExpiredReservationCleaner  (tek iterasyon: süresi dolanları sil)
```

| Seviye | Ne kanıtlanır | Nasıl |
|---|---|---|
| Unit — iş | Süresi dolan silinir, aktif kalır, sınır (`== now`) dahil | `ExpiredReservationCleaner` + SQLite + `FakeTimeProvider` |
| Unit — döngü | Aralık dolmadan çalışmaz, dolunca **tam bir kez** çalışır | Sahte cleaner + `FakeTimeProvider.Advance` |
| Host | Servis gerçek `Program.cs`'te kayıtlı, DI + EF Core ile birlikte çalışıyor | `BooksApiFactory` + `factory.Clock.Advance` + `/health/reservation-cleanup` |
| Host | Kapanışta uzun süren iterasyon **iptal edilir**, uygulama asılı kalmaz | Minimal `Host` + `StopAsync` + süre bütçesi |

- **`Task.Delay` yok:** zamanı `FakeTimeProvider` sürer. `PeriodicTimer(Interval, timeProvider)` sahte saate bağlıdır.
- **Sabit bekleme yok:** entegrasyon testi gözlemlenebilir bir koşulu (`CompletedRuns` arttı mı?)
  **en fazla 5 sn** boyunca kısa aralıklarla sorar.
- `BooksApiFactory` gerçek saati `FakeTimeProvider` ile değiştirir; test `Advance` demedikçe
  servis **hiç tetiklenmez** — diğer testleri etkilemez.

⚠️ **.NET 10 tuzağı (flaky test dersi!):** .NET 10'dan itibaren `BackgroundService`,
`ExecuteAsync`'i arka plan iş parçacığında başlatır. Timer `ExecuteAsync` içinde kurulursa,
test saati timer'dan **önce** ilerletebilir → tik hiç gelmez → test **ara sıra** düşer.
Çözüm: timer `StartAsync` içinde, host başlamadan önce kurulur. (Bu repoda ilk sürüm tam
olarak bu yüzden 12 çalıştırmanın 4'ünde düştü; düzeltmeden sonra 25/25 geçti — Modül 06'daki
"flaky test" konusunun canlı örneği.)

⚠️ **.NET 11 tuzağı (entegrasyon testi neyi yakalar?):** .NET 11'de `double` → `decimal`
dönüşümü tam ikili değeri verir: `(decimal)189.9d` artık `189.9` değil,
`189.90000000000000568434188608`. `AppDbContext` fiyatı önceden SQLite'ta `HasConversion<double>()`
ile saklıyordu; .NET 11'e geçişte unit testlerin hepsi geçti, ama
`PostBook_ThenGetById_RoundTripsThroughTheRealPipeline` düştü. Çözüm: para değeri kuruş olarak
`long` saklanır. Gerçek veritabanından geçen gidiş-dönüş testinin değerini gösteren bir örnek.

## Uçtan uca testler — Playwright (Konu 10)

`BooksApiFactory` uygulamayı **bellekte** (TestServer) çalıştırır; tarayıcı oraya bağlanamaz.
`BooksAppServer`, .NET 10'un `UseKestrel(0)` + `StartServer()` desteğiyle **aynı `Program.cs`'i
gerçek bir portta** ayağa kaldırır; Playwright'ın Chromium'u o adrese gider.

| Karar | Neden |
|---|---|
| Ayrı proje (`*.E2E.Tests`) | Tarayıcı indirir, gerçek port açar, yavaştır — hızlı testleri bekletmesin |
| Sadece 3 test, kritik yolculuklar | Piramidin tepesi: pahalı ve kırılgan; davranışın çoğu zaten alt katmanlarda test edildi |
| Rol / etiket / `data-testid` locator'ları | Kullanıcının gördüğüne bağlı; CSS değişince test kırılmaz |
| `Expect(...)` otomatik bekler | `Thread.Sleep` / `Task.Delay` yok |
| Veri DB'ye doğrudan eklenir (`SeedAsync`) | Arrange için UI kullanmak yavaş ve kırılgandır; yalnızca test edilen adım UI'dan |
| Paylaşımlı SQLite in-memory (`Cache=Shared`) | Kestrel istekleri paralel işler; her `DbContext` kendi bağlantısını açar |
| Port `0` | İşletim sistemi boş port seçer → CI'da çakışma yok |
| Başarısız testte trace | `bin/.../playwright-traces/*.zip` → https://trace.playwright.dev ile açılır |

**Tarayıcı kurulumu:** `BooksAppServer` ilk çalıştırmada
`Microsoft.Playwright.Program.Main(["install", "chromium"])` çağırır. PowerShell (`playwright.ps1`)
**gerekmez**; Chromium bir kez indirilir, sonraki çalıştırmalar önbellekten gelir
(macOS: `~/Library/Caches/ms-playwright`, Linux: `~/.cache/ms-playwright`).
Linux CI'da sistem kütüphaneleri eksikse: `pwsh bin/Debug/net11.0/playwright.ps1 install --with-deps chromium`.

## WireMock.Net

`ExternalApiTests` gerçek bir HTTP sunucusu başlatır ve şunları test eder:

- istek eşleştirme ve **giden isteğin doğruluğu** (`LogEntries`),
- 404 → 400, 500 → **502** dönüşümü (bizim sözleşmemiz),
- **gecikme enjeksiyonu**,
- **senaryo durumu** (ilk çağrı 500, ikinci 200 — yeniden deneme testi).

⚠️ Her testin başında `factory.CurrencyServer.Reset()` çağrılır; aksi halde önceki
testin kuralları sızar.

## Sınıfta sorulacak sorular

1. `DeleteBook_WithoutAuthentication_Returns401` testi unit testte yazılabilir miydi?
2. `TestAuthHandler` neden üretimdeki OAuth yığınının yerine geçiyor?
   Bu neyi test etmiyor?
3. `HttpPipelineTests` içindeki testler paylaşılan bir veritabanı kullanıyor.
   İzolasyon nasıl sağlanıyor?
4. `ReservationCleanupService` timer'ı `ExecuteAsync` içinde kursaydı hangi test, neden
   **ara sıra** düşerdi? `Thread.Sleep(100)` eklemek neden gerçek çözüm değildir?
5. E2E testindeki üç senaryonun hangisi daha alt bir seviyede (entegrasyon/unit) zaten
   kanıtlanmış durumda? E2E'de yine de neden tutuyoruz?
