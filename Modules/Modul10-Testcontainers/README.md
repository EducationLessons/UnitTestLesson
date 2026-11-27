# Modül 10 — Testcontainers

**Projeler:** `M10.ContainerApi` · `M10.ContainerApi.Tests` · `M10.AppHost` · `M10.AppHost.Tests`
**Test sayısı:** 24 (Testcontainers 22 + Aspire sistem testi 2)

```bash
# Docker çalışıyor olmalı
dotnet test Modules/Modul10-Testcontainers/M10.ContainerApi.Tests
dotnet test Modules/Modul10-Testcontainers/M10.AppHost.Tests      # Aspire (KONU 07)
```

İlk çalıştırmada `postgres:17-alpine`, `redis:7-alpine`, `rabbitmq:4.1-alpine` ve
`confluentinc/cp-kafka:7.9.0` imajları indirilir (birkaç dakika sürebilir).
Sonraki çalıştırmalar birkaç saniyede tamamlanır.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Tek kullanımlık gerçek altyapı | `02-PostgresBehaviourTests.cs` |
| 02 · Senaryonun ihtiyacı kadar altyapı başlat | `Infrastructure/01-InfrastructureFixture.cs`, `Infrastructure/05-BrokerFixtures.cs` |
| 03 · Async fixture ile yaşam döngüsü | aynı dosya (`IAsyncLifetime`, `ICollectionFixture`) |
| 04 · Migration ve seed testin parçası | `MigrateAsync()` + `Migrations_CreateTheExpectedSchema` |
| 05 · Veritabanı durumunu Respawn ile sıfırla | `Infrastructure/01-InfrastructureFixture.cs` (`ResetDatabaseAsync` / `TruncateDatabaseAsync`) + `03-RespawnResetTests.cs` |
| 06 · Mesaj broker'larını gerçek protokolle test et | `06-RabbitMqMessagingTests.cs`, `07-KafkaMessagingTests.cs` (+ `04-RedisCacheTests.cs`) |
| 07 · Dağıtık uygulamayı .NET Aspire ile test et | `M10.AppHost/AppHost.cs` + `M10.AppHost.Tests/01-AppHostSystemTests.cs` |
| 08 · GitHub Actions | `.github/workflows/modules-ci.yml` |
| 09 · Kapsama raporu | Kök `README.md` |

## Bu modüldeki testler neden başka türlü yazılamaz?

| Test | SQLite / InMemory ile |
|---|---|
| `UniqueIndex_IsEnforcedByPostgres_WithSpecificErrorCode` | PostgreSQL hata kodu `23505` alınamaz |
| `Ilike_IsCaseInsensitive_WhileLikeIsCaseSensitive` | SQLite'ta `LIKE` **duyarsızdır** → tam ters sonuç |
| `ArrayColumn_SupportsContainsQuery` | `text[]` sütunu ve dizi sorgusu yok |
| `TimestampWithTimeZone_RoundTripsAsUtc` | `timestamptz` semantiği yok |
| `Cache_HonoursTimeToLive` | TTL'in gerçekten dolmasını taklit edemezsiniz |
| `TopicRouting_DeliversOnlyMatchingPrioritiesToUrgentQueue` | Routing key ↔ binding eşleşmesini broker yapar |
| `UnacknowledgedMessage_IsRedelivered_WhenConsumerCrashes` | Ack/yeniden teslim semantiği sahte kuyrukta yok |
| `EventsWithSameKey_ArriveInPublishOrder_OnASinglePartition` | Bölüm (partition) ve anahtar→bölüm eşlemesi yok |
| `ConsumerGroup_ResumesFromCommittedOffset_AfterRestart` | Consumer group offset'i broker'da saklanır |

> **Modül 09 ile köprü:** Modül 09'daki SQLite testi `LIKE`'ın büyük/küçük harf duyarsız
> olduğunu "doğruluyordu". Modül 10 aynı sorgunun PostgreSQL'de **duyarlı** olduğunu
> gösteriyor. İkisini yan yana göstermek, sadakat tartışmasının en çarpıcı anıdır.

## Fixture tasarım kararları

| Karar | Neden |
|---|---|
| İmaj etiketi **sabit** (`postgres:17-alpine`) | `latest` = testlerin bir gün habersiz kırılması |
| `Task.WhenAll(...StartAsync())` | İki container paralel başlar, saniyeler kazanılır |
| `StartAsync` hazır olmayı bekler | Sabit `Thread.Sleep` yerine gözlemlenebilir koşul |
| `MigrateAsync()` (≠ `EnsureCreated`) | **Dağıtım yolunu** da test eder |
| `ICollectionFixture` | Container pahalıdır; tüm sınıflar tek örneği paylaşır |
| Sıfırlama: **Respawn** (`ResetDatabaseAsync`) | Paylaşılan kaynakta **deterministik sıfırlama**; yeni tablolar otomatik dahil |
| `TablesToIgnore = ["__EFMigrationsHistory"]` | Migration geçmişi silinirse EF şemayı yeniden kurmaya çalışır |
| `TRUNCATE ... RESTART IDENTITY` (`TruncateDatabaseAsync`) | Elle alternatif; kimlik sayacını da sıfırlar ama her tabloda SQL'i güncellemek gerekir |
| `redisOptions.AllowAdmin = true` | `FLUSHDB` için gerekli (**üretimde açmayın**) |
| `WithCleanUp(true)` + `DisposeAsync` | CI'da container sızıntısını önler |
| Broker'lar **ayrı** `IClassFixture`'da | Sadece onları isteyen test sınıfı RabbitMQ/Kafka'yı başlatır |
| RabbitMQ publisher confirm açık | `BasicPublishAsync` yönlendirme bitince döner → kuyruk sayıları güvenilir |
| Her test **benzersiz** exchange/kuyruk/topic/grup adı | Paylaşılan broker'da testler birbirini kirletmez |
| Kafka konusu **açıkça** oluşturulur | Bölüm sayısı broker varsayılanına bırakılmaz |
| `KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS=0` | Yeni consumer group'un 3 sn beklemesi testte sadece yavaşlıktır |
| `EnableAutoCommit = false` + elle `Commit` | Offset iş bitince yazılır (at-least-once) |

## Yaşam döngüsü kapsamı seçimi

| Kapsam | İzolasyon | Maliyet |
|---|---|---|
| Test başına container | ✅ en güçlü | ❌ çok yavaş |
| **Collection fixture + sıfırlama** ← bu repo | ⚠️ sıfırlamaya bağlı | ✅ makul |
| Süit başına, sıfırlamasız | ❌ testler birbirini kirletir | ✅ en hızlı |

## Respawn ile sıfırlama (slayt 103)

Respawner, migration'lardan **sonra** fixture başına **bir kez** kurulur; her testten önce
`ResetAsync` çağrılır:

```csharp
_respawner = await Respawner.CreateAsync(_respawnConnection, new RespawnerOptions
{
    DbAdapter = DbAdapter.Postgres,
    SchemasToInclude = ["public"],
    TablesToIgnore = ["__EFMigrationsHistory"],
});

public Task ResetDatabaseAsync() => _respawner.ResetAsync(_respawnConnection);
```

> **Ölçülmüş davranış** (`Respawn_DoesNotRestartIdentity_WhileTruncateRestartIdentityDoes`):
> Respawn 7 satırları siler ama PostgreSQL kimlik sayacını **sıfırlamaz** — bir sonraki satır
> kaldığı yerden devam eder. `TRUNCATE ... RESTART IDENTITY` ise sayacı 1'e döndürür.
> Ders: testler `Id == 1` gibi sabit kimliklere değil, **iş anahtarına** (`Reference`) güvenmeli.

## .NET Aspire ile sistem testi (slayt 105)

`M10.AppHost` uygulamanın kaynak grafiğini tanımlar: `postgres:17-alpine` + `tickets` veritabanı,
`redis:7-alpine` ve `M10.ContainerApi` (`api`). API bağlantı dizelerini mevcut adlarıyla
(`Postgres`, `Redis`) alır; `Database__MigrateOnStartup=true` ile açılışta migration uygular.

`M10.AppHost.Tests` AppHost'un **tamamını** başlatır, `api` kaynağı `/health` kontrolünü geçene
kadar **3 dakikalık sınırla** bekler ve gerçek HTTP üzerinden "talep oluştur → oku" senaryosunu
çalıştırır. `[Trait("Kapsam", "Sistem")]` ile etiketlidir.

**Aspire 17 "Project v2":** `M10.AppHost` düz `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost` paketini
kullanır (eski `Aspire.AppHost.Sdk` artık eskimiş). API, `ProjectReference` + `AddProject<Projects.T>`
yerine `AddDotnetProject("api", "../M10.ContainerApi/M10.ContainerApi.csproj")` ile **yolu verilerek**
eklenir; bu API henüz deneysel olduğu için `ASPIREDOTNETPROJECT001` yalnızca o bildirim için kapatılır.
DCP ve dashboard **Aspire CLI** paketinden gelir: derlemeden önce CLI kurulu olmalıdır
(`dotnet tool install -g Aspire.Cli` veya https://get.aspire.dev).

| | Testcontainers (`M10.ContainerApi.Tests`) | Aspire (`M10.AppHost.Tests`) |
|---|---|---|
| Ne başlar | Testin istediği container'lar | AppHost'un tüm grafiği (container + proje) |
| Kurulum nerede | Test fixture'ında, elle | AppHost'ta — yerel geliştirmeyle **aynı** |
| Hız | Hızlı (paylaşılan fixture) | Daha yavaş |
| Ne zaman | Altyapı davranışı, sorgu sadakati | Az sayıda uçtan uca sistem testi |

## Mesaj broker'ları (RabbitMQ / Kafka)

Uygulama tarafı: `M10.ContainerApi/Messaging/` — `TicketCreated` olayı, JSON sözleşmesi
(enum'lar **metin** olarak), `ITicketEventPublisher` ve iki uygulaması.

| Broker | Yayıncı | Neyi kanıtlıyoruz |
|---|---|---|
| RabbitMQ | `RabbitMqTicketEventPublisher` (topic exchange, `ticket.created.<öncelik>`) | Gövde + AMQP özellikleri, topic routing, ack edilmeyen mesajın yeniden teslimi |
| Kafka | `KafkaTicketEventPublisher` (anahtar = müşteri e-postası) | Anahtar + başlık round-trip, anahtar başına sıra, consumer group offset'i |

Altın kurallar (slayt 104):

- Her teste **benzersiz kuyruk/konu adı** verin.
- **Gözlemlenebilir bir koşulu sınırlı süreyle** bekleyin — sabit `Sleep` değil
  (`Channel.ReadAsync` + `CancellationTokenSource`, `ConsumeExactly(..., count)`).
- Yayınlanan ve tüketilen **iş olaylarını** doğrulayın, altyapı çağrılarını değil.

## Migration'ları yeniden üretmek

```bash
cd Modules
dotnet dotnet-ef migrations add YeniMigration \
  --project Modul10-Testcontainers/M10.ContainerApi/M10.ContainerApi.csproj \
  --output-dir Data/Migrations
```

`dotnet-ef` yerel araç olarak `.config/dotnet-tools.json` içinde tanımlıdır
(`dotnet tool restore` ile kurulur).

## CI'da çalıştırma

GitHub Actions runner'larında Docker hazır gelir; ayrı bir `services:` tanımı gerekmez.
Bkz. repo kökündeki `.github/workflows/modules-ci.yml`.

## Sınıfta sorulacak sorular

1. `MigrateAsync` yerine `EnsureCreated` kullansaydık hangi hatayı kaçırırdık?
2. Container'ları test başına başlatmak izolasyonu artırır. Neden yapmıyoruz?
3. `Truncate_RestartsIdentitySequence` testi neden var? Neyi koruyor?
   Respawn kimlik sayacını sıfırlamıyorsa, hangi testler kırılırdı?
4. `Cache_HonoursTimeToLive` testi 600 ms bekliyor. Bu "sabit gecikme" karşıtı kurala
   aykırı mı? (Tartışma: TTL burada **senaryonun kendisi**.)
5. `ConsumerGroup_ResumesFromCommittedOffset_AfterRestart` "hiç mesaj gelmedi" demek için
   neden sabit süre beklemiyor? (İpucu: bilinen son olayın **ilk** gelen olay olması.)
6. RabbitMQ'da tüketici neden **idempotent** olmalı? `MessageId` bu konuda nasıl yardım eder?
7. Aspire sistem testi ile Testcontainers testi aynı hatayı yakalar mı? Hangisini ne zaman seçersiniz?
