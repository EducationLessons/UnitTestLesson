# Modül 09 — Integration Testing

**Projeler:** `M09.IntegrationApi` · `M09.IntegrationApi.Tests`
**Test sayısı:** 21

```bash
dotnet test Modules/Modul09-IntegrationTesting/M09.IntegrationApi.Tests
```

> Docker gerekmez. Bu modül SQLite in-memory + WireMock.Net kullanır.
> Gerçek PostgreSQL için **Modül 10**.

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Entegrasyon testi gerçek bir sınırı geçer | `HttpPipelineTests.cs` |
| 02 · Unit–integration sınırını tanımla | Aşağıdaki tablo |
| 03 · WebApplicationFactory | `Infrastructure/BooksApiFactory.cs` |
| 04 · Servisleri test ortamı için değiştir | aynı dosya (`ConfigureTestServices`) + `Infrastructure/TestAuthHandler.cs` |
| 05 · EF Core test altyapısını dürüstçe seç | `EfCoreProviderTests.cs` |
| 06 · Gerçek DbContext sorgu davranışı | aynı dosya |
| 07 · WireMock.Net ile dış API simülasyonu | `ExternalApiTests.cs` |
| 08 · Entegrasyon testlerini ayrı projede tut | `Infrastructure/ApiCollection.cs` + bu proje yapısı |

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
