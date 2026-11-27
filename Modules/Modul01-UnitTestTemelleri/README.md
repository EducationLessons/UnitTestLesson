# Modül 01 — Unit Test Temelleri

**Projeler:** `M01.Foundations` (uygulama) · `M01.Foundations.Tests` (xUnit v2, ana test projesi)
· `M01.Foundations.MSTestExamples` · `M01.Foundations.NUnitExamples` · `M01.Foundations.XUnitV3Examples`
**Test sayısı:** 30 (xUnit v2: 12 · MSTest: 6 · NUnit: 6 · xUnit v3: 6)

```bash
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.Tests
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.MSTestExamples
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.NUnitExamples
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.XUnitV3Examples
```

## Konu → dosya eşlemesi

| Slayt konusu | Nerede |
|---|---|
| 01 · Unit test, tanımı | `Tests/Unit/01-DiscountPolicyTests.cs` |
| 02 · Unit / Integration / E2E | `Tests/Integration/03-PricingServiceIntegrationTests.cs` |
| 03 · Test piramidi | `[Trait("Kapsam", ...)]` etiketleri + aşağıdaki filtreleme |
| 04 · MSTest, NUnit ve xUnit | `MSTestExamples/01-DiscountPolicyMSTests.cs` (karşılaştırma tablosu), `NUnitExamples/01-DiscountPolicyNUnitTests.cs` — aynı senaryolar xUnit karşılığıyla yan yana |
| 05 · xUnit v2 ve v3 | `XUnitV3Examples/01-XUnitV3FeatureTests.cs` (`ValueTask` IAsyncLifetime, `TestContext.Current`, `Assert.SkipWhen`, `OutputType=Exe`) |
| 06 · Microsoft.Testing.Platform | `XUnitV3Examples` projesi — aşağıdaki "Aynı proje, üç runner" bölümü |
| 07 · Çözümü test kapsamına göre organize et | `Tests/Unit/` ve `Tests/Integration/` klasörleri |

## Ana fikir

Fark **kullanılan framework değil, geçilen sınırdır.**
`DiscountPolicyTests` ve `PricingServiceIntegrationTests` ikisi de xUnit ile yazıldı;
ama ikincisi iki gerçek bileşeni birbirine bağlıyor.

## Kapsama göre filtreleme (test piramidini canlı göstermek için)

```bash
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.Tests --filter "Kapsam=Unit"
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.Tests --filter "Kapsam=Integration"
```

CI'da tipik kullanım: her commit'te `Kapsam=Unit`, merge öncesi hepsi.

## Sınıfta sorulacak sorular

1. `PricingService` neden bir arayüz (`IExchangeRateProvider`) alıyor da doğrudan
   `HttpClient` kullanmıyor? → **dikiş yeri (seam)** kavramı.
2. `DiscountPolicy.CalculateDiscount(1000)` testi neden ayrı bir test hak ediyor?
   → `>` ile `>=` karışıklığı en sık yapılan hatadır (Modül 06'daki mutasyon testine köprü).
3. `CalculateDiscount_IsDeterministic` testi gerçek bir projede yazılır mıydı?
   → Hayır; buradaki amacı kavramı göstermek. (Modül 06: "önemsiz test" tartışması.)

## Aynı proje, üç runner (slayt 8–9)

`M01.Foundations.XUnitV3Examples` bir xUnit v3 projesidir; yani **kendi kendine çalışan bir Exe**.
Aynı testler üç farklı yoldan çalıştırılabilir:

```bash
P=Modules/Modul01-UnitTestTemelleri/M01.Foundations.XUnitV3Examples

# 1) VSTest — çözümün geri kalanıyla birlikte, IDE'ler ve CI için
dotnet test $P

# 2) xUnit'in kendi in-process konsol runner'ı (adaptör yok, test SDK'sı yok)
dotnet run --project $P

# 3) Microsoft.Testing.Platform (MTP) runner'ı
dotnet run --project $P -p:UseMicrosoftTestingPlatformRunner=true -p:IsTestingPlatformApplication=true
```

Framework testleri **tanımlar**; platform (VSTest / MTP) testleri **keşfeder ve çalıştırır**.
Üç çıktıda da aynı 6 test geçer.

### Neden proje varsayılan olarak MTP'yi kapatıyor?

xunit.v3 4.x varsayılan olarak bir MTP uygulamasıdır. .NET 10 ve sonrası SDK'larda bir MTP projesi,
VSTest modundaki `dotnet test` içinde çalışmaz:

```
error : Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later.
```

Çözümdeki diğer tüm projeler VSTest kullandığından, bu projede
`IsTestingPlatformApplication=false` ve `UseMicrosoftTestingPlatformRunner=false` ayarlı.
Slayt 9'un dersi tam olarak bu: **bir repoda tek platform kullanın; VSTest/MTP karışık çalıştırmayın.**

### "Zero tests ran" notu güncel mi? (SDK 11.0.100 ile denendi)

Kök README, SDK 10.0.400 ile `global.json` → MTP moduna geçildiğinde `dotnet test`'in
"Zero tests ran" (çıkış kodu 5) döndüğünü yazıyor. **SDK 11.0.100 ile bu sorun tekrarlanmadı:**
ayrı bir kopyada `global.json` içine `{ "test": { "runner": "Microsoft.Testing.Platform" } }`
yazıp `dotnet test --project <v3 projesi>` çalıştırıldığında 6/6 test geçti (çıkış kodu 0).
Yani tüm repoyu xUnit v3 + MTP'ye taşımak artık mümkün; bu repoda VSTest'te kalınmasının
tek sebebi mevcut 300+ testin ve IDE/CI ayarlarının tutarlılığı.

## Tüm repoyu xUnit v3'e taşımak (isteyen için)

1. `Directory.Build.props` içinde `xunit` + `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk`
   yerine `xunit.v3` paketini koyun ve `<OutputType>Exe</OutputType>` ekleyin.
2. `IAsyncLifetime` uygulamalarını `Task` → `ValueTask` olarak güncelleyin.
3. Çözüm köküne `global.json` ekleyin:

```json
{ "test": { "runner": "Microsoft.Testing.Platform" } }
```

4. SDK 10+ ile `dotnet test` sözdizimi değişir: `dotnet test --project <proj>` / `--solution <sln>`.
