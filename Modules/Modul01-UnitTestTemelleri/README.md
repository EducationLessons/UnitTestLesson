# Modül 01 — Unit Test Temelleri

**Projeler:** `M01.Foundations` (uygulama) · `M01.Foundations.Tests` (test)
**Test sayısı:** 12

```bash
dotnet test Modules/Modul01-UnitTestTemelleri/M01.Foundations.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Nerede |
|---|---|
| 01 · Unit test, tanımı | `Tests/Unit/DiscountPolicyTests.cs` |
| 02 · Unit / Integration / E2E | `Tests/Integration/PricingServiceIntegrationTests.cs` |
| 03 · Test piramidi | `[Trait("Kapsam", ...)]` etiketleri + aşağıdaki filtreleme |
| 04–06 · MSTest/NUnit/xUnit, v2–v3, MTP | Kök `README.md` → "xUnit v2 mi, v3 mü?" |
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

## xUnit v3'e geçiş (isteyen için)

`.csproj` içindeki `xunit` + `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk`
paketlerini kaldırıp yerine tek paket koyun:

```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="xunit.v3" Version="4.0.0" />
</ItemGroup>
```

ve çözüm köküne `global.json` ekleyin:

```json
{ "test": { "runner": "Microsoft.Testing.Platform" } }
```

xUnit v3 projeleri **kendi kendine çalışan uygulamalardır** — `dotnet run --project <TestProj>`
ile de çalıştırılabilirler. (Bu makinedeki SDK 10.0.400 ile `dotnet test` MTP modunun
neden çalışmadığı kök README'de anlatılıyor.)
