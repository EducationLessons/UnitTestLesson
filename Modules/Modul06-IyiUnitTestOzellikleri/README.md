# Modül 06 — İyi Bir Unit Testin Özellikleri

**Projeler:** `M06.BestPractices` · `M06.BestPractices.Tests`
**Test sayısı:** 32

```bash
dotnet test Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01–02 · Dört nitelik ve denge | `FourQualitiesTests.cs` |
| 03 · Kırılgan ve mantık yüklü testler | `BrittleAndLogicHeavyTests.cs` |
| 04 · Sıra bağımlılığını ortadan kaldır | `OrderIndependenceTests.cs` |
| 05 · Kapsam yanıltabilir | `CoverageAndMutationTests.cs` |
| 06 · Mutasyon testi | aynı dosya + aşağıdaki Stryker bölümü |
| 07 · Legacy kodu test altına al | `CharacterizationTests.cs` + `Legacy/LegacyReportGenerator.cs` |

## Dört nitelik (Khorikov çerçevesi)

| Nitelik | Ne demek |
|---|---|
| Regresyon koruması | Hata yakalama gücü |
| Refactoring dayanıklılığı | İç yapı değişince **yanlış alarm vermeme** |
| Hızlı geri bildirim | Çalışma süresi |
| Bakım kolaylığı | Okuma ve değiştirme maliyeti |

Hiçbir test dördünü birden maksimize edemez. **Portföy** dengelenir, tek test değil.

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
> ile yapıyor. `ToUpperInvariant()` Türkçe `ı` harfini `I` yapmaz — bu, testin
> geliştiricinin makinesinde geçip CI'da kırılmasının klasik sebebidir.

## Sınıfta sorulacak sorular

1. `FourQualitiesTests.TrivialTest_HasWeakProtection` testi silinmeli mi?
   Silmemek için ne gerekir?
2. `BrittleAndLogicHeavyTests.BAD_LogicHeavyTest_...` testi bugün geçiyor.
   Hangi durumda **hatalı kodu da geçirirdi**?
3. Karakterizasyon testi ile normal bir unit test arasındaki amaç farkı ne?
