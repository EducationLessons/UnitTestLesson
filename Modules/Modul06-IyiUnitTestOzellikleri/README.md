# Modül 06 — İyi Bir Unit Testin Özellikleri

**Projeler:** `M06.BestPractices` · `M06.BestPractices.Tests`
**Test sayısı:** 73

```bash
dotnet test Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01–02 · Dört nitelik ve denge | `01-FourQualitiesTests.cs` + `DortNitelik/` (nitelik başına bir klasör: kod + test) |
| 03 · Kırılgan ve mantık yüklü testler | `02-BrittleAndLogicHeavyTests.cs` |
| 04 · Sıra bağımlılığını ortadan kaldır | `03-OrderIndependenceTests.cs` |
| 05 · Kararsız (flaky) testleri teşhis et | `04-FlakyTestDiagnosisTests.cs` + `Flaky/03-FlakyProneCode.cs` |
| 06 · Kapsam yanıltabilir | `05-CoverageAndMutationTests.cs` |
| 07 · Mutasyon testi | aynı dosya + aşağıdaki Stryker bölümü |
| 08 · Legacy kodu test altına al | `06-CharacterizationTests.cs` + `Legacy/04-LegacyReportGenerator.cs` |

## Dört nitelik (Khorikov çerçevesi)

| Nitelik | Ne demek |
|---|---|
| Regresyon koruması | Hata yakalama gücü |
| Refactoring dayanıklılığı | İç yapı değişince **yanlış alarm vermeme** |
| Hızlı geri bildirim | Çalışma süresi |
| Bakım kolaylığı | Okuma ve değiştirme maliyeti |

Hiçbir test dördünü birden maksimize edemez. **Portföy** dengelenir, tek test değil.

Her niteliğin kendi klasörü var; **test edilecek kod (01) ve testi (02) aynı klasörde** durur.
Hepsi `M06.BestPractices.Tests/DortNitelik/` altında:

| Nitelik | Klasör | Test edilecek kod | Test kodu | Kanıt |
|---|---|---|---|---|
| Regresyon koruması | `01-RegresyonKorumasi/` | `01-PointsCalculator.cs`<br>`03-OrderSummaryCalculator.cs` | `02-RegressionProtectionTests.cs`<br>`04-WeakAssertionTests.cs` | Zayıf GİRDİ: sınır örneklenmezse hatalı sürüm (`BuggyPointsCalculator`) yakalanmaz<br>Zayıf DOĞRULAMA: toplam doğrulanmazsa adet çarpımını unutan sürüm yakalanmaz |
| Refactoring dayanıklılığı | `02-RefactoringDayanikliligi/` | `01-Baskets.cs` | `02-RefactoringResistanceTests.cs` | `ListBasket` → `DictionaryBasket`: private alana bağlı test yanlış alarm verir, davranış testi geçer |
| Hızlı geri bildirim | `03-HizliGeriBildirim/` | `01-DiscountCode.cs`<br>`03-PriceConverter.cs` | `02-FastFeedbackTests.cs`<br>`04-SlowDependencyTests.cs` | Yavaş SAAT: gerçek saati bekleyen test vs. `FakeTimeProvider` ile 30 gün ilerleten test<br>Yavaş BAĞIMLILIK: gerçek kur servisini bekleyen test vs. sabit kur veren stub |
| Bakım kolaylığı | `04-BakimKolayligi/` | `01-ShippingFeeCalculator.cs` | `02-MaintainabilityTests.cs` | Dört kuralı tek testte deneyen `BAD_Test1` vs. tek kurallı, adı kuralı söyleyen testler |

> Ders kolaylığı için bu klasörde üretim kodu test projesinin içinde durur; gerçek projede ayrı projede olur.

## Kararsız (flaky) testler

`FlakyTestDiagnosisTests` içinde **gerçekten kararsız test yoktur**. Her kök neden için:

- `BAD_...` testi, kararsızlığın sebebini **deterministik olarak kanıtlar**
  (aynı an iki saat diliminde iki farklı gün; aynı sayı iki kültürde iki farklı metin;
  işten kısa sabit bekleme işi bitmemiş bırakır).
- `GOOD_...` testi, kök nedeni ortadan kaldıran kararlı sürümdür.

| Kök neden | Kararsız sürüm | Kararlı sürüm |
|---|---|---|
| Zaman / saat dilimi | `DateTime.Now` | `TimeProvider` + `FakeTimeProvider` |
| Kültür | `ToString("N2")` | `ToString("N2", culture)` |
| Rastgele veri | `new Random()` | `new Random(seed)` — seed'i loglayın |
| Sabit bekleme | `await Task.Delay(100)` | gözlemlenebilir koşul + `WaitAsync(timeout)` |
| Paylaşılan durum | `static` değişebilir alan | test başına taze durum (bkz. KONU 04) |

### Karantina — Skip değil, görünür ayırma

Düzeltilemeyen kararsız test silinmez, sessizce `Skip` edilmez. Takip edilen issue
numarasıyla işaretlenir ve ana CI hattından filtreyle çıkarılır:

```bash
# Ana hat: karantinadakiler hariç
dotnet test Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests --filter "Karantina!=ISSUE-123"

# Ayrı karantina işi: sadece karantinadakiler
dotnet test Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests --filter "Karantina=ISSUE-123"
```

> Otomatik **retry** ("CI'da 3 kez dene") belirtiyi raporlar, çözmez: üretimdeki
> gerçek bir yarış durumunu da yeşile boyar.

## Modülün belkemiği: aynı kapsam, farklı koruma

`CoverageAndMutationTests` içinde iki test var:

- `BAD_HighCoverage_ZeroProtection` — tüm dalları **çalıştırır**, hiçbirini
  **doğrulamaz**. Kapsama yüzdesi yükselir, koruma sıfırdır.
- `GOOD_SameCoverage_StrongProtection` — aynı satırlar, ama her satır için
  beklenen sonuç yazılı.

Bu ikisini yan yana göstermek, "kapsam bir kalite notu değildir" dersinin en net hâlidir.

### Mutasyon testini canlı çalıştırma

```bash
dotnet tool install -g dotnet-stryker
cd Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests
dotnet stryker
```

`LoyaltyPointsCalculator` içinde Stryker'ın deneyeceği mutantlar ve onları öldüren testler:

| Mutasyon | Öldüren test satırı |
|---|---|
| `amountSpent < MinimumSpend` → `<=` | `[InlineData(100.00, Standard, false, 10)]` |
| `1.25m` → `1.20m` | `[InlineData(1_000, Silver, false, 125)]` |
| `multiplier *= 2m` → `*= 3m` | `[InlineData(1_000, Gold, true, 300)]` |
| `Math.Min` → `Math.Max` | `[InlineData(100_000, Gold, true, 5_000)]` |

## Legacy'den refactoring'e

`Legacy/LegacyReportGenerator` üç hastalığa sahip: `static` mutable sayaç,
`DateTime.Now` ve karışık sorumluluklar. Bu yüzden testleri:
- sayacı elle sıfırlamak zorunda (`ResetCounterForTests`),
- paralellikten çıkarılmak zorunda (`DisableParallelization = true`).

`ReportGenerator` (refactor edilmiş hâl) ise `TimeProvider` + `IReportSequence` alır.
`CharacterizationTests.RefactoredGenerator_IsNowSafeToRunInParallel` bunun kazancını
50 paralel çağrıyla kanıtlıyor.

> **Kültür notu:** `ReportGenerator` biçimlendirmeyi `CultureInfo.GetCultureInfo("tr-TR")`
> ile yapıyor. `ToUpperInvariant()` Türkçe `ı` harfini `I` yapmaz; `i` harfini de
> `İ` değil `I` yapar — bu, testin
> geliştiricinin makinesinde geçip CI'da kırılmasının klasik sebebidir.

## Sınıfta sorulacak sorular

1. `FourQualitiesTests.TrivialTest_HasWeakProtection` testi silinmeli mi?
   Silmemek için ne gerekir?
2. `BrittleAndLogicHeavyTests.BAD_LogicHeavyTest_...` testi bugün geçiyor.
   Hangi durumda **hatalı kodu da geçirirdi**?
3. Karakterizasyon testi ile normal bir unit test arasındaki amaç farkı ne?
4. CI'da haftada bir kırılan bir test için ilk üç adımınız ne olur?
   "Retry ekleyelim" neden kabul edilebilir bir cevap değil?
