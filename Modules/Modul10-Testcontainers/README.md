# Modül 10 — Testcontainers

**Projeler:** `M10.ContainerApi` · `M10.ContainerApi.Tests`
**Test sayısı:** 13

```bash
# Docker çalışıyor olmalı
dotnet test Modules/Modul10-Testcontainers/M10.ContainerApi.Tests
```

İlk çalıştırmada `postgres:17-alpine` ve `redis:7-alpine` imajları indirilir.
Sonraki çalıştırmalar birkaç saniyede tamamlanır.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Tek kullanımlık gerçek altyapı | `PostgresBehaviourTests.cs` |
| 02 · Senaryonun ihtiyacı kadar altyapı başlat | `Infrastructure/InfrastructureFixture.cs` |
| 03 · Async fixture ile yaşam döngüsü | aynı dosya (`IAsyncLifetime`, `ICollectionFixture`) |
| 04 · Migration ve seed testin parçası | `MigrateAsync()` + `Migrations_CreateTheExpectedSchema` |
| 05 · Broker/altyapıyı gerçek protokolle test et | `RedisCacheTests.cs` |
| 06 · GitHub Actions | `.github/workflows/modules-ci.yml` |
| 07 · Kapsama raporu | Kök `README.md` |

## Bu modüldeki testler neden başka türlü yazılamaz?

| Test | SQLite / InMemory ile |
|---|---|
| `UniqueIndex_IsEnforcedByPostgres_WithSpecificErrorCode` | PostgreSQL hata kodu `23505` alınamaz |
| `Ilike_IsCaseInsensitive_WhileLikeIsCaseSensitive` | SQLite'ta `LIKE` **duyarsızdır** → tam ters sonuç |
| `ArrayColumn_SupportsContainsQuery` | `text[]` sütunu ve dizi sorgusu yok |
| `TimestampWithTimeZone_RoundTripsAsUtc` | `timestamptz` semantiği yok |
| `Cache_HonoursTimeToLive` | TTL'in gerçekten dolmasını taklit edemezsiniz |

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
| `TRUNCATE ... RESTART IDENTITY` | Paylaşılan kaynakta **deterministik sıfırlama** |
| `redisOptions.AllowAdmin = true` | `FLUSHDB` için gerekli (**üretimde açmayın**) |
| `WithCleanUp(true)` + `DisposeAsync` | CI'da container sızıntısını önler |

## Yaşam döngüsü kapsamı seçimi

| Kapsam | İzolasyon | Maliyet |
|---|---|---|
| Test başına container | ✅ en güçlü | ❌ çok yavaş |
| **Collection fixture + sıfırlama** ← bu repo | ⚠️ sıfırlamaya bağlı | ✅ makul |
| Süit başına, sıfırlamasız | ❌ testler birbirini kirletir | ✅ en hızlı |

## Mesaj broker'ları (RabbitMQ / Kafka)

Testcontainers'ın `Testcontainers.RabbitMq` ve `Testcontainers.Kafka` modülleri
aynı deseni izler. Altın kurallar:

- Her teste **benzersiz kuyruk/konu adı** verin.
- **Gözlemlenebilir bir koşulu sınırlı süreyle** bekleyin — sabit `Sleep` değil.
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
4. `Cache_HonoursTimeToLive` testi 600 ms bekliyor. Bu "sabit gecikme" karşıtı kurala
   aykırı mı? (Tartışma: TTL burada **senaryonun kendisi**.)
