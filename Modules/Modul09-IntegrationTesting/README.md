# Modül 09 — Integration Testing

**Projeler:** `M09.IntegrationApi` · `M09.IntegrationApi.Tests` · `M09.IntegrationApi.E2E.Tests`
**Test sayısı:** 66 (63 unit + entegrasyon, 3 uçtan uca) — 19'u Docker ister

```bash
# Unit + entegrasyon testleri (Docker çalışıyor olmalı; PostgreSQL + RabbitMQ container'ları ~3 sn)
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.Tests

# Docker YOKSA: PostgreSQL ve RabbitMQ kullanan integration testleri hariç (~1 sn)
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.Tests --filter "Kapsam!=Docker"

# Uçtan uca (E2E) Playwright testleri — ilk çalıştırmada Chromium indirilir (~150 MB, ~1 dk)
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.E2E.Tests

# Çözümün tamamında E2E HARİÇ her şey
dotnet test UnitTestLesson.sln --filter "Kapsam!=E2E"
```

> Modülün çoğu Docker'sız çalışır (SQLite in-memory + WireMock.Net).
> İstisnalar `10-BookServiceIntegrationTests.cs`, `11-RabbitMqQueueServiceTests.cs` ve `12-BookServiceMoqIntegrationTests.cs`: Testcontainers ile
> **gerçek PostgreSQL ve RabbitMQ** kullanır (`[Trait("Kapsam", "Docker")]`). Testcontainers'ın ayrıntıları için **Modül 10**.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Entegrasyon testi gerçek bir sınırı geçer | `04-HttpPipelineTests.cs` |
| 02 · Unit–integration sınırını tanımla | `09-BookServiceUnitTests.cs`, `10-BookServiceIntegrationTests.cs`, `11-RabbitMqQueueServiceTests.cs`, `12-BookServiceMoqIntegrationTests.cs` + aşağıdaki bölüm |
| 03 · WebApplicationFactory | `Infrastructure/01-BooksApiFactory.cs` |
| 04 · Servisleri test ortamı için değiştir | aynı dosya (`ConfigureTestServices`) + `Infrastructure/02-TestAuthHandler.cs` |
| 05 · EF Core test altyapısını dürüstçe seç | `05-EfCoreProviderTests.cs` |
| 06 · Gerçek DbContext sorgu davranışı | aynı dosya |
| 07 · WireMock.Net ile dış API simülasyonu | `06-ExternalApiTests.cs` |
| 08 · Arka plan servislerini iki seviyede test et | `07-BackgroundServiceUnitTests.cs`, `08-BackgroundServiceIntegrationTests.cs` + `M09.IntegrationApi/Background/10-ReservationCleanup.cs` |
| 09 · Entegrasyon testlerini ayrı projede tut | `Infrastructure/03-ApiCollection.cs` + bu proje yapısı |
| 10 · Playwright ile uçtan uca testler | `M09.IntegrationApi.E2E.Tests/03-BookCatalogJourneyTests.cs` + `Infrastructure/01-BooksAppServer.cs` + `M09.IntegrationApi/wwwroot/index.html` |

## Unit mi, integration mı?

| Test ediyorsam… | Tür |
|---|---|
| Süreç içi saf mantık | **Unit** |
| Gerçek EF sağlayıcısı, dosya sistemi, HTTP host, broker | **Integration** |

> Riski açığa çıkarabilecek **en küçük** sınırı seçin.

## API katmanları: Endpoint → Service → Repository

Endpoint'lerde iş mantığı **yoktur**; yalnızca servisi çağırıp sonucu HTTP durum koduna çevirirler.

```
Endpoints/09-BookEndpoints.cs      HTTP ↔ sonuç çevirisi (201 / 400 / 404 / 409 / 502)
        │
Services/07-BookService.cs         İŞ KURALLARI: doğrulama, ISBN çakışması, önbellek, olay yayınlama
        │   bağımlılıkları: IBookRepository, IMemoryCache, ILogger<BookService>, IQueueService
        │
        ├── Repositories/04-BookRepository.cs  SORGULAR: EF Core (sıralama, LIKE, benzersiz indeks)
        │           │
        │   Data/03-AppDbContext.cs            Veritabanı
        │
        └── Messaging/11-QueueService.cs       IQueueService → RabbitMqQueueService → RabbitMQ
                                               (kitap eklenince "book-created" kuyruğuna BookCreatedEvent)
```

`Services/08-BookPriceService.cs` kur çevirme hesabını (`BookService` + `ICurrencyClient`) yapar.

### Aynı servis, iki seviyede test

`BookService` kurucusuna ne verildiği, testin türünü belirler:

| Bağımlılık | Unit — `09-BookServiceUnitTests.cs` | Integration — `10-BookServiceIntegrationTests.cs` |
|---|---|---|
| `IBookRepository` | **Sahte** (`Mock<IBookRepository>`) | **Gerçek** `BookRepository` + `AppDbContext` + **PostgreSQL** (EF Core + Npgsql, Testcontainers) |
| `IMemoryCache` | Gerçek `MemoryCache` (süreç içi, hızlı) | Gerçek `MemoryCache` |
| `ILogger<BookService>` | `NullLogger` | `NullLogger` |
| `IQueueService` | **Sahte** (`Mock<IQueueService>`) | **Gerçek** `RabbitMqQueueService` + **RabbitMQ** (Testcontainers) |

| | Unit | Integration |
|---|---|---|
| Kanıtladığı | Servisin **kararları**: geçersiz istek repository'ye gitmez, çakışmada ekleme yapılmaz, ikinci okuma önbellekten gelir, "yok" sonucu önbelleğe alınmaz | Kararlar **+ sorgular**: satır gerçekten yazılır, fiyat bozulmadan döner, `ORDER BY` çalışır, `LIKE` PostgreSQL'de harf duyarlıdır, benzersiz indeks ikinci ISBN'i (`23505`), `varchar(20)` uzun ISBN'i (`22001`) reddeder |
| Kanıtlayamadığı | SQL'e çeviri, indeks, sağlayıcı davranışı (cevapları testte **biz** yazıyoruz) | HTTP katmanı: routing, yetkilendirme, JSON (→ `04-HttpPipelineTests.cs`) |
| Geçilen gerçek sınır | Yok | Veritabanı ve mesaj broker'ı: Docker'daki PostgreSQL + RabbitMQ (host ve HTTP yok) |

`Infrastructure/04-PostgresFixture.cs` ve `05-RabbitMqFixture.cs` container'ları `DockerCollection` için
**bir kez** başlatır; koleksiyondaki sınıflar paylaşır. `AppDbContext` üretimdekiyle aynıdır, değişen tek şey `UseNpgsql`.

**Seed data:** her test `ResetAsync` + `SeedAsync` ile aynı 3 kitapla başlar (Ada, Kayıp Zaman, Zeytin Ağacı;
ISBN'ler `SeedIsbns` sabitlerinde). Okuma testlerinde Arrange adımı yoktur. Seed, servis üzerinden değil
doğrudan `DbContext` ile eklenir: `BookService.CreateAsync` bozulursa yalnızca onun testleri kırılır.

**SQLite ile yazılsaydı yanıltacak iki test:**

| Test | SQLite | PostgreSQL |
|---|---|---|
| `SearchAsync_WithDifferentCase_FindsNothingOnPostgres` | `ZAMAN` araması kitabı **bulur** | **Bulmaz** (`LIKE` harf duyarlı) |
| `Repository_AddingIsbnLongerThanTheColumn_IsRejectedByTheDatabase` | 21 karakterlik ISBN **kaydedilir** | **Reddedilir** (`varchar(20)`) |

> **Önbellek ve test izolasyonu:** `IMemoryCache` host boyunca yaşar. `BooksApiFactory.ResetDatabaseAsync`
> veritabanıyla birlikte önbelleği de temizler; yoksa önceki testin kitabı aynı `Id` ile sonraki teste sızar.

### Kuyruk: mock'lu test ve gerçek test

`BookService.CreateAsync` kitabı kaydettikten sonra `IQueueService` ile `BookCreatedEvent` yayınlar.
Aynı davranış iki seviyede test edilir; ikisi **farklı soruları** cevaplar:

| | Mock'lu — `09-BookServiceUnitTests.cs` | Gerçek — `10-...IntegrationTests.cs`, `11-RabbitMqQueueServiceTests.cs` |
|---|---|---|
| Soru | Servis **yayınlamaya karar verdi mi?** | Mesaj **gerçekten kuyruğa ulaştı mı?** |
| Nasıl | `queue.Verify(q => q.PublishAsync(...), Times.Once)` | Mesaj RabbitMQ'dan bağımsız bir tüketiciyle okunur |
| Yakaladığı | Yanlış kuyruk adı, yanlış içerik, reddedilen istekte yayın | Bağlantı, kuyruk tanımı, kablodaki JSON, AMQP özellikleri, sıra, broker'a ulaşılamama |
| Hız | Milisaniye | Container başlatma birkaç saniye |

> "`PublishAsync` çağrıldı" demek "mesaj kuyruğa ulaştı" demek **değildir**. Örnek:
> `PublishAsync_WithEvent_WritesCamelCaseJsonToTheQueue` kablodaki gövdede `ı` harfinin `\u0131` olarak
> gittiğini gösterir; mock'lu testte bu görünmez.

**Karma seçenek — `12-BookServiceMoqIntegrationTests.cs`:** veritabanı gerçek, kuyruk mock.
"Integration test" her bağımlılığın gerçek olması demek değildir; geçilecek sınırı siz seçersiniz.

| Dosya | Repository | Kuyruk | Docker |
|---|---|---|---|
| `09-BookServiceUnitTests.cs` | Mock | Mock | Yok |
| `12-BookServiceMoqIntegrationTests.cs` | Gerçek (PostgreSQL) | Mock | PostgreSQL |
| `10-BookServiceIntegrationTests.cs` | Gerçek (PostgreSQL) | Gerçek (RabbitMQ) | PostgreSQL + RabbitMQ |

Mock'un burada kazandırdığı: `CreateAsync_WhenPublishFails_ThrowsButTheBookStaysInTheDatabase` yayını tam
kayıttan sonra başarısız kılar ve kitabın veritabanında **kaldığını** gösterir (Outbox ihtiyacının kanıtı).

`BooksApiFactory` (HTTP hattı testleri) ve `BooksAppServer` (E2E) `IQueueService`'i bellek içi bir sahteyle
değiştirir; o testler RabbitMQ istemez.

### Kural serviste durmak zorunda mıydı? — Rich domain model

`BookService.CreateAsync` içindeki doğrulama ve ISBN çakışma kontrolü, `Book` yalnızca veri taşıdığı
(anemik model) için serviste durur. `M09.IntegrationApi.Tests/RichDomainModel/` klasörü aynı kuralları
domain'e taşıyan **ayrı** bir örnektir (kod ve test aynı klasörde; mevcut API'ye dokunmaz):

| Dosya | İçerik |
|---|---|
| `01-BookCatalog.cs` | `Isbn` (değer nesnesi), `CatalogBook`, `BookCatalog` (aggregate) — kurallar burada |
| `02-CatalogService.cs` | İncelmiş servis: yükle → `catalog.Add(...)` → kaydet. Tek `if` yok |
| `03-BookCatalogTests.cs` | Kuralların testi: mock, cache, logger, `async` **yok** |
| `04-CatalogServiceTests.cs` | Servisin testi: yalnızca orkestrasyon (2 test) |

| Kural | Anemik (`BookService`) | Rich (`RichDomainModel/`) |
|---|---|---|
| ISBN boş olamaz | Serviste `if` | `Isbn` kurucusu |
| Fiyat pozitif olmalı | Serviste `if` | `CatalogBook` kurucusu |
| Aynı ISBN iki kez eklenemez | Serviste `repository.ExistsByIsbnAsync` | `BookCatalog.Add` |
| Çakışma testinde mock | "`ExistsByIsbnAsync` true dönsün" | Gerekmez; kitap gerçekten eklenir |

> **Sınırı:** `BookCatalog` benzersizliği garanti etmek için kitapların hepsini bellekte tutar. Küçük kümelerde
> doğru tasarımdır; milyonlarca satırlık tabloda son garanti yine veritabanındaki benzersiz indekstir.

## `BooksApiFactory` ne yapıyor?

```
Gerçek Program.cs başlangıç yolu çalışır  (DI, middleware, routing — hepsi gerçek)
         │
         ├─ Katmanlar   → Endpoint, BookService, BookRepository GERÇEK
         ├─ Veritabanı  → SQLite in-memory ile DEĞİŞTİRİLİR
         ├─ Kuyruk      → InMemoryQueueService ile DEĞİŞTİRİLİR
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
   `BookServiceUnitTests` ile `BookServiceIntegrationTests` arasındaki tek fark nedir;
   `Repository_AddingSeededIsbnAgain_IsRejectedByTheDatabase` neden unit testte yazılamaz?
2. `TestAuthHandler` neden üretimdeki OAuth yığınının yerine geçiyor?
   Bu neyi test etmiyor?
3. `HttpPipelineTests` içindeki testler paylaşılan bir veritabanı kullanıyor.
   İzolasyon nasıl sağlanıyor?
4. `ReservationCleanupService` timer'ı `ExecuteAsync` içinde kursaydı hangi test, neden
   **ara sıra** düşerdi? `Thread.Sleep(100)` eklemek neden gerçek çözüm değildir?
5. E2E testindeki üç senaryonun hangisi daha alt bir seviyede (entegrasyon/unit) zaten
   kanıtlanmış durumda? E2E'de yine de neden tutuyoruz?
