# Modern .NET Testing — Eğitim Modülleri

Bu klasör, **Modern .NET Testing Masterclass** sunumundaki 10 modülün (+ mimari karşılaştırması için Modül 11–12) her biri için
çalışan, derlenen ve testleri geçen örnek kod içerir.

- Her modül **kendi klasöründe**.
- Her modülde **bir uygulama projesi** + **bir test projesi** var
  (Modül 01'de ayrıca MSTest, NUnit ve xUnit v3 karşılaştırma projeleri; Modül 09'da Playwright
  E2E projesi; Modül 10'da Aspire AppHost ve sistem testi projesi; Modül 11–12'de
  katman başına bir proje + ayrı Unit ve Integration test projeleri).
- Tüm kod yorumları **Türkçe**; kod ve test isimleri sektör standardı İngilizce.

> **Toplam: 490 test** — 489 geçiyor, 1 tanesi `[Fact(Skip = ...)]` dersini göstermek için
> kasıtlı olarak atlanıyor.

---

## Hızlı başlangıç

```bash
dotnet build UnitTestLesson.sln
dotnet test UnitTestLesson.sln
```

Modül 10 (Testcontainers ve Aspire) ve Modül 09'daki `BookServiceIntegrationTests` (PostgreSQL) için **Docker'ın çalışıyor olması** gerekir.
Modül 09'daki Playwright testleri ilk çalıştırmada Chromium'u **kendisi indirir** (~1 dk).
Docker ve tarayıcı olmadan diğer testler sorunsuz çalışır:

```bash
dotnet test UnitTestLesson.sln --filter "FullyQualifiedName!~M10&Kapsam!=E2E&Kapsam!=Docker"
```

Tek bir modülü çalıştırmak:

```bash
dotnet test Modules/Modul05-TestEdilebilirTasarimVeMoq/M05.TestableDesign.Tests
```

---

## Modül haritası

| # | Klasör | Uygulama projesi | Test sayısı | Ana konular |
|---|--------|------------------|-------------|-------------|
| 01 | `Modul01-UnitTestTemelleri` | `M01.Foundations` | 30 | Unit test tanımı, unit/integration/E2E sınırı, test piramidi, MSTest/NUnit/xUnit karşılaştırması, xUnit v3 + MTP, çözüm organizasyonu |
| 02 | `Modul02-xUnitVeAssert` | `M02.XUnitBasics` | 34 | AAA, xUnit yaşam döngüsü, tüm Assert aileleri, FluentAssertions, snapshot (elle + Verify) |
| 03 | `Modul03-TheoryVeVeriOdakliTestler` | `M03.DataDriven` | 62 | Fact/Theory, InlineData/MemberData/ClassData/TheoryData, Trait, Skip, fixture'lar, paralellik, property-based (elle + FsCheck + CsCheck) |
| 04 | `Modul04-TestDoubleTurleri` | `M04.TestDoubles` | 10 | Dummy, Stub, Fake, Spy, Mock — **elle yazılmış** |
| 05 | `Modul05-TestEdilebilirTasarimVeMoq` | `M05.TestableDesign` | — | Test edilebilir tasarım, Moq temelleri, TimeProvider, builder/AutoFixture/Bogus |
| 06 | `Modul06-IyiUnitTestOzellikleri` | `M06.BestPractices` | 73 | Dört nitelik, kırılgan/mantık yüklü test, sıra bağımsızlığı, flaky test teşhisi ve karantina, kapsam, mutasyon testi, legacy |
| 07 | `Modul07-AspNetCoreMvcVeApi` | `M07.WebApp` | 53 | MVC controller (Index/Details/Create/Edit/Delete), ActionResult, ModelState, FluentValidation, API CRUD, Minimal API, TempData/Claims, TDD |
| 08 | `Modul08-KatmanliMimariVeDDD` | `M08.LayeredDdd` | 61 | Value object/Entity/Aggregate, değişmezler, alan olayları, CQRS handler + pipeline (MediatR'sız), subcutaneous, mimari testler |
| 09 | `Modul09-IntegrationTesting` | `M09.IntegrationApi` | 55 | WebApplicationFactory, servis değiştirme, test auth, EF sağlayıcı seçimi, WireMock.Net, background service, Playwright E2E |
| 10 | `Modul10-Testcontainers` | `M10.ContainerApi` | 24 | PostgreSQL + Redis + RabbitMQ + Kafka container, async fixture, migration'lar, Respawn, .NET Aspire, CI, kapsama raporu |
| 11 | `Modul11-KlasikKatmanliMimari` | `M11.Layered.*` | 16 | Anemik model, şişman servis, 6 bağımlılıklı unit testin zorluğu, `DateTime.UtcNow` gizli bağımlılığı, WebApplicationFactory integration testi |
| 12 | `Modul12-CleanArchitecture` | `M12.Clean.*` | 27 | Aynı iş zengin domain ile: mock'suz domain testleri, saf fiyatlandırma fonksiyonu, `TimeProvider`, zengin modelin EF Core kalıcılık testi |

---

## Neden bu teknoloji yığını?

| Seçim | Sürüm | Gerekçe |
|-------|-------|---------|
| .NET | `net11.0` | Sunumdaki tüm modern API'ler (TimeProvider, TypedResults, `ExecuteDeleteAsync`) mevcut |
| xUnit | `2.9.3` (+ v3 `4.0.3` demo) | Bkz. aşağıdaki **xUnit v2 / v3** notu |
| MSTest / NUnit | `4.5.3` / `5.0.0` | Sadece Modül 01 karşılaştırması |
| Moq | `4.21.0` | Sunumun mock kütüphanesi |
| NSubstitute | `6.2.0` | Moq'a alternatif (Modül 05) |
| Verify.Xunit | `31.12.5` | Snapshot testi (Modül 02) |
| FsCheck.Xunit / CsCheck | `3.6.0` / `5.0.1` | Property-based test (Modül 03) |
| FluentAssertions | `7.2.2` | **7.x Apache-2.0 ve ücretsizdir**; 8.x ticari lisansa geçti |
| Testcontainers | `4.17.0` | PostgreSQL, Redis, RabbitMQ ve Kafka modülleri |
| WireMock.Net | `2.31.0` | Programlanabilir HTTP sınırı |
| NetArchTest.Rules | `1.3.2` | Mimari kuralları çalıştırılabilir test yapmak |
| Respawn | `7.0.0` | Testler arası veritabanı sıfırlama (Modül 10), Apache-2.0 |
| Microsoft.Playwright.Xunit | `1.65.0` | Tarayıcı ile uçtan uca test (Modül 09), MIT |
| Aspire (Hosting, Testing) | `17.0.0` | Dağıtık uygulamanın sistem testi (Modül 10), MIT. AppHost "Project v2" modelinde; Aspire CLI gerekir |
| MediatR | **yok** | 13.x ve sonrası ticari lisanslı; Modül 08'deki CQRS örneği elle yazılmış bir dispatcher kullanır |

Sürümler **merkezi olarak** [`Modules/Directory.Packages.props`](Directory.Packages.props) içinde tutulur
(Central Package Management). Ortak derleme ayarları ise
[`Modules/Directory.Build.props`](Directory.Build.props) içindedir — adı `.Tests` ile biten her proje
otomatik olarak test paketlerini alır.

### xUnit v2 mi, v3 mü? (eğitmen notu)

Sunumun 8–9. slaytları xUnit v3'ten ve Microsoft.Testing.Platform'dan (MTP) bahsediyor.
Ana modüller **xUnit v2 + VSTest** ile çalışır; v3 ve MTP, Modül 01'deki
`M01.Foundations.XUnitV3Examples` projesinde ayrı olarak gösterilir.

- `dotnet test` (VSTest) ile çözümün geri kalanıyla birlikte çalışır.
- `dotnet run --project ...` ile **kendi kendini çalıştıran** (self-executing) test uygulaması olarak çalışır.
- MTP ile: `dotnet run --project ... -p:UseMicrosoftTestingPlatformRunner=true -p:IsTestingPlatformApplication=true`

Eskiden bu notta yazan "SDK 10.0.400 + MTP = Zero tests ran" sorunu **.NET SDK 11.0.100'de
tekrarlanmıyor**. Repo yine de bilinçli olarak tek platformda (VSTest) kalıyor; slayt 9'un
uyarısı: aynı repoda VSTest ve MTP çalıştırmalarını karıştırmayın.
Tüm repoyu v3'e taşımak için adımlar Modül 01 README'sinde.

---

## Kod kapsama raporu (Modül 10, Konu 09)

```bash
dotnet test UnitTestLesson.sln --collect:"XPlat Code Coverage"
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:Html
open coveragereport/index.html
```

> Modül 06'nın dersini unutmayın: kapsama bir **kalite notu değil**, bir **boşluk bulma aracıdır**.

## Mutasyon testi (Modül 06, Konu 07)

```bash
dotnet tool install -g dotnet-stryker
cd Modules/Modul06-IyiUnitTestOzellikleri/M06.BestPractices.Tests
dotnet stryker
```

`05-CoverageAndMutationTests.cs` içindeki `BAD_...` ve `GOOD_...` testlerini karşılaştırarak
"aynı kapsam, farklı koruma" dersini canlı gösterebilirsiniz.

---

## Önerilen ders akışı

1. **Modül 01–03** — temel: ne test ediyoruz, nasıl yazıyoruz, veriyi nasıl besliyoruz.
2. **Modül 04–05** — bağımlılıklar: önce elle test double, sonra Moq. Bu sıra önemlidir;
   Moq'u önce gösterirseniz öğrenciler "sihir" sanır.
3. **Modül 06** — durup değerlendirme: iyi test neye benzer?
4. **Modül 07–08** — gerçek mimarilerde test: web katmanı ve alan katmanı.
5. **Modül 09–10** — sınırları gerçekten geçmek: in-memory host, sonra gerçek altyapı.
6. **Modül 11–12** — aynı iş, iki mimari: anemik modelde test neden zor, zengin modelde neden kolay?

### Modül içi okuma sırası

Her projedeki `.cs` dosyaları okuma sırasına göre numaralıdır (`01-`, `02-`, …); numara
alt klasörler dahil **proje genelinde** tek bir sıradır. Test projelerinde yardımcı dosyalar
(double, fixture, builder) onları ilk kullanan testten hemen önce gelir.
`Program.cs`, `AppHost.cs` ve EF migration'ları numarasızdır.

Modül içinde proje sırası: **önce uygulama projesi, sonra test projesi.** Birden fazla test
projesi olan modüller:

- **Modül 01:** `M01.Foundations` → `.Tests` → `.MSTestExamples` → `.NUnitExamples` → `.XUnitV3Examples`
- **Modül 09:** `M09.IntegrationApi` → `.Tests` → `.E2E.Tests`
- **Modül 10:** `M10.ContainerApi` → `M10.ContainerApi.Tests` → `M10.AppHost` → `M10.AppHost.Tests`
- **Modül 11:** `Core` → `Repository` → `Service` → `API` → `Unit.Tests` → `Integration.Tests`
- **Modül 12:** `Domain` → `Application` → `Infrastructure` → `Api` → `Unit.Tests` → `Integration.Tests`

Her modül klasöründe, o modülün **kendi README'si** vardır: konu → dosya eşlemesi,
çalıştırma komutu ve sınıfta sorulacak tartışma soruları.
