# Modül 03 — Theory ve Veri Odaklı Testler

**Projeler:** `M03.DataDriven` · `M03.DataDriven.Tests`
**Test sayısı:** 57 (56 geçer + 1 kasıtlı `Skip`)

```bash
dotnet test Modules/Modul03-TheoryVeVeriOdakliTestler/M03.DataDriven.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Fact ve Theory | `FactVsTheoryTests.cs` |
| 02 · InlineData | `InlineDataTests.cs` |
| 03 · MemberData | `MemberDataTests.cs` |
| 04 · ClassData ve TheoryData | `ClassDataAndTheoryDataTests.cs` |
| 05 · Trait ve Skip | `TraitAndSkipTests.cs` |
| 06 · IClassFixture | `ClassFixtureTests.cs` |
| 07 · Collection fixture | `CollectionFixtureTests.cs` |
| 08 · Paralellik ve izolasyon | `ParallelIsolationTests.cs` |
| 09 · Asenkron testler | `AsyncTestTests.cs` |
| 10 · Property-based test | `PropertyBasedTests.cs` |

## Öne çıkan anlar

**Veri kaynağı seçim rehberi**

| İhtiyaç | Kullan |
|---|---|
| 2–5 basit satır, teste yakın dursun | `[InlineData]` |
| Karmaşık nesne veya programatik üretim | `[MemberData]` |
| Birden çok sınıfın paylaştığı veri kümesi | `[MemberData(..., MemberType = typeof(X))]` |
| Ayrı bir sınıf olmayı hak eden büyük küme | `[ClassData]` + `TheoryData<T…>` |

**Fixture seçimi**

| Kapsam | Araç | Bedeli |
|---|---|---|
| Tek test sınıfı | `IClassFixture<T>` | yok |
| Birden çok sınıf | `[CollectionDefinition]` + `ICollectionFixture<T>` | o sınıflar paralel çalışmaz |

**Property-based test.** `PropertyBasedTests.ToRomanThenParse_IsRoundTripForEveryValidNumber`
1..3999 aralığının tamamını tarıyor. Rastgelelik kullanan diğer testlerde **tohum sabit**
(`Seed = 20260314`) — aksi halde kırılan testi bir daha üretemezsiniz.

## Kategoriye göre çalıştırma

```bash
dotnet test Modules/Modul03-TheoryVeVeriOdakliTestler/M03.DataDriven.Tests --filter "Kategori=Hizli"
dotnet test Modules/Modul03-TheoryVeVeriOdakliTestler/M03.DataDriven.Tests --filter "Konu=Kargo"
```

## Sınıfta sorulacak sorular

1. `[InlineData]` neden `new Coupon(...)` gibi bir nesne alamaz? (Cevap: öznitelik
   argümanları **derleme zamanı sabiti** olmak zorunda.)
2. `TypedPasswordScenarios` (TheoryData'dan türeyen), `PasswordScenarios`
   (`IEnumerable<object[]>`) yerine neden tercih edilir?
3. `TraitAndSkipTests` içindeki `Skip` mesajını inceleyin: bir Skip'te
   **sahip** ve **çıkış koşulu** neden şart?
4. `ReferenceDataStore.InstanceCount` neden `static`? Gerçek testlerde static durumdan
   kaçınmamız gerekmiyor muydu? (Cevap: evet — burada sadece fixture'ın
   çalıştığını kanıtlamak için bir öğretim aracı.)
