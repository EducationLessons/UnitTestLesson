# Modern .NET Testing — Eğitim Modülleri

Bu klasör, **Modern .NET Testing Masterclass** sunumundaki 10 modülün her biri için
çalışan, derlenen ve testleri geçen örnek kod içerir.

- Her modül **kendi klasöründe**.
- Her modülde **bir uygulama projesi** + **bir test projesi** var.
- Tüm kod yorumları **Türkçe**; kod ve test isimleri sektör standardı İngilizce.

> **Toplam: 311 test** — 310 geçiyor, 1 tanesi `[Fact(Skip = ...)]` dersini göstermek için
> kasıtlı olarak atlanıyor.

---

## Hızlı başlangıç

```bash
dotnet build UnitTestLesson.sln
dotnet test UnitTestLesson.sln
```

Modül 10 (Testcontainers) için **Docker'ın çalışıyor olması** gerekir.
Docker olmadan diğer 9 modül sorunsuz çalışır:

```bash
dotnet test UnitTestLesson.sln --filter "FullyQualifiedName!~M10"
```

Tek bir modülü çalıştırmak:

```bash
dotnet test Modules/Modul05-TestEdilebilirTasarimVeMoq/M05.TestableDesign.Tests
```

---

## Modül haritası

| # | Klasör | Uygulama projesi | Test sayısı | Ana konular |
|---|--------|------------------|-------------|-------------|
| 01 | `Modul01-UnitTestTemelleri` | `M01.Foundations` | 12 | Unit test tanımı, unit/integration/E2E sınırı, test piramidi, çözüm organizasyonu |
| 02 | `Modul02-xUnitVeAssert` | `M02.XUnitBasics` | 31 | AAA, xUnit yaşam döngüsü, tüm Assert aileleri, FluentAssertions, snapshot |
| 03 | `Modul03-TheoryVeVeriOdakliTestler` | `M03.DataDriven` | 57 | Fact/Theory, InlineData/MemberData/ClassData/TheoryData, Trait, Skip, fixture'lar, paralellik, property-based |
| 04 | `Modul04-TestDoubleTurleri` | `M04.TestDoubles` | 10 | Dummy, Stub, Fake, Spy, Mock — **elle yazılmış** |
| 05 | `Modul05-TestEdilebilirTasarimVeMoq` | `M05.TestableDesign` | 40 | Test edilebilir tasarım, Moq'un tamamı, TimeProvider, builder/AutoFixture/Bogus, ILogger, HttpClient, aşırı mock'lama |
| 06 | `Modul06-IyiUnitTestOzellikleri` | `M06.BestPractices` | 32 | Dört nitelik, kırılgan/mantık yüklü test, sıra bağımsızlığı, kapsam, mutasyon testi, legacy |
| 07 | `Modul07-AspNetCoreMvcVeApi` | `M07.WebApp` | 47 | MVC controller, ActionResult, ModelState, FluentValidation, API CRUD, Minimal API, TempData/Claims, TDD |
| 08 | `Modul08-KatmanliMimariVeDDD` | `M08.LayeredDdd` | 48 | Value object/Entity/Aggregate, değişmezler, alan olayları, use case handler, subcutaneous, mimari testler |
| 09 | `Modul09-IntegrationTesting` | `M09.IntegrationApi` | 21 | WebApplicationFactory, servis değiştirme, test auth, EF sağlayıcı seçimi, WireMock.Net |
| 10 | `Modul10-Testcontainers` | `M10.ContainerApi` | 13 | PostgreSQL + Redis container, async fixture, migration'lar, CI, kapsama raporu |

---

## Neden bu teknoloji yığını?

| Seçim | Sürüm | Gerekçe |
|-------|-------|---------|
| .NET | `net10.0` | Sunumdaki tüm modern API'ler (TimeProvider, TypedResults, `ExecuteDeleteAsync`) mevcut |
| xUnit | `2.9.3` | Bkz. aşağıdaki **xUnit v2 / v3** notu |
| Moq | `4.20.72` | Sunumun mock kütüphanesi |
| FluentAssertions | `7.2.2` | **7.x Apache-2.0 ve ücretsizdir**; 8.x ticari lisansa geçti |
| Testcontainers | `4.15.0` | PostgreSQL ve Redis modülleri |
| WireMock.Net | `2.15.0` | Programlanabilir HTTP sınırı |
| NetArchTest.Rules | `1.3.2` | Mimari kuralları çalıştırılabilir test yapmak |

Sürümler **merkezi olarak** [`Modules/Directory.Packages.props`](Directory.Packages.props) içinde tutulur
(Central Package Management). Ortak derleme ayarları ise
[`Modules/Directory.Build.props`](Directory.Build.props) içindedir — adı `.Tests` ile biten her proje
otomatik olarak test paketlerini alır.

### xUnit v2 mi, v3 mü? (eğitmen notu)

Sunumun 8. slaytı xUnit v3'ten ve Microsoft.Testing.Platform'dan (MTP) bahsediyor.
Bu repoda **bilinçli olarak xUnit v2 + VSTest** kullanıldı. Sebep:

> Bu makinedeki **.NET SDK 10.0.400**, `dotnet test`'in MTP moduyla
> **Microsoft.Testing.Platform 2.3.3** (xUnit v3 4.0.0'ın zorunlu kıldığı sürüm) arasında
> uyumsuzdur: `global.json` ile MTP'ye geçildiğinde test modülü başlar ama
> **"Zero tests ran" (çıkış kodu 5)** döner. Aynı sorun MSTest ile de tekrarlanıyor,
> yani xUnit'e özgü değil — SDK ↔ MTP sürüm uyumsuzluğu.

xUnit v2, sunumun anlattığı her şeyi (Fact, Theory, InlineData, MemberData, ClassData,
TheoryData, IClassFixture, Collection fixture, IAsyncLifetime, Assert ailesi) birebir kapsıyor.
v3'e geçmek istediğinizde yapılacaklar Modül 01 README'sinde adım adım yazıyor.

---

## Kod kapsama raporu (Modül 10, Konu 07)

```bash
dotnet test UnitTestLesson.sln --collect:"XPlat Code Coverage"
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:Html
open coveragereport/index.html
```

> Modül 06'nın dersini unutmayın: kapsama bir **kalite notu değil**, bir **boşluk bulma aracıdır**.

## Mutasyon testi (Modül 06, Konu 06)

```bash
dotnet tool install -g dotnet-stryker
cd Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests
dotnet stryker
```

`CoverageAndMutationTests.cs` içindeki `BAD_...` ve `GOOD_...` testlerini karşılaştırarak
"aynı kapsam, farklı koruma" dersini canlı gösterebilirsiniz.

---

## Önerilen ders akışı

1. **Modül 01–03** — temel: ne test ediyoruz, nasıl yazıyoruz, veriyi nasıl besliyoruz.
2. **Modül 04–05** — bağımlılıklar: önce elle test double, sonra Moq. Bu sıra önemlidir;
   Moq'u önce gösterirseniz öğrenciler "sihir" sanır.
3. **Modül 06** — durup değerlendirme: iyi test neye benzer?
4. **Modül 07–08** — gerçek mimarilerde test: web katmanı ve alan katmanı.
5. **Modül 09–10** — sınırları gerçekten geçmek: in-memory host, sonra gerçek altyapı.

Her modül klasöründe, o modülün **kendi README'si** vardır: konu → dosya eşlemesi,
çalıştırma komutu ve sınıfta sorulacak tartışma soruları.
