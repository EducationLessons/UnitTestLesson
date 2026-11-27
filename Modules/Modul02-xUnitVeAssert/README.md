# Modül 02 — xUnit'e Giriş ve Assert Metotları

**Projeler:** `M02.XUnitBasics` · `M02.XUnitBasics.Tests`
**Test sayısı:** 34

```bash
dotnet test Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests
```

## Konu → dosya eşlemesi

| Slayt konusu | Dosya |
|---|---|
| 01 · Test projesi oluşturma | `.csproj` dosyaları + kök `Directory.Build.props` |
| 02 · Arrange–Act–Assert | `01-FirstTestTests.cs` |
| 03 · xUnit yaşam döngüsü | `02-LifecycleTests.cs` (constructor, `IDisposable`, `IAsyncLifetime`) |
| 04 · Testleri niyete göre adlandır | Davranış testleri `Metot_Senaryo_BeklenenSonuc` deseninde (örn. `Create_WithBlankInput_Throws`); assert kataloğu ve yaşam döngüsü testleri iki parçalı `Konu_NeGösterir` biçiminde (örn. `Equal_ComparesValues`) |
| 05 · Temel assert'ler | `03-CoreAssertionTests.cs` |
| 06 · Metin assert'leri | `04-StringAssertionTests.cs` |
| 07 · Aralık ve tip assert'leri | `05-RangeAndTypeAssertionTests.cs` |
| 08 · İstisna testleri | `06-ExceptionAssertionTests.cs` |
| 09 · FluentAssertions | `07-FluentAssertionsTests.cs` |
| 10 · Verify / snapshot | Önce mekanizma: `08-SnapshotTests.cs` + `Snapshots/Invoice.verified.txt` — sonra kütüphane: `09-VerifySnapshotTests.cs` + `Snapshots/Verify/*.verified.txt` |

## Öne çıkan anlar

**Yaşam döngüsü.** `LifecycleTests` içindeki iki test de `_counter`'ı artırıyor ve ikisi de
`1` görüyor. Çünkü xUnit **her test için sınıfın yeni bir örneğini** yaratır.
Bu, `[SetUp]`/`[TearDown]` ihtiyacını ortadan kaldırır ve sızıntıyı imkânsız kılar.

**En dar assert'i seç.** `Assert.True(list.Count == 1)` yerine `Assert.Single(list)`:
ikincisi test kırıldığında listede kaç eleman olduğunu da söyler.

**Türkçe metin tuzağı.** `StringAssertionTests.Compare_WithExplicitStringComparison`
testi `"ISIK"` ile `"ışık"`ın `OrdinalIgnoreCase`'de eşit **olmadığını** gösteriyor.
Ordinal kurallar noktasız `ı`'yı `I` ile eşlemez (`"ISIK"` ile `"ısık"` da eşit değildir);
örnekteki `ş` ile `S` de zaten eşleşmez.
`InvoiceRenderer` de `string.Create(culture, ...)` kullanıyor — aksi halde snapshot testi
başka kültüre sahip bir makinede kırılırdı.

## Snapshot testini canlı göstermek

```bash
# 1) Onaylanmış dosyayı silin
rm Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests/Snapshots/Invoice.verified.txt

# 2) Test kırılır ve .received.txt üretir
dotnet test Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests

# 3) Çıktıyı İNCELEYİN, sonra onaylayın
cp Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests/bin/Debug/net10.0/Snapshots/Invoice.received.txt \
   Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests/Snapshots/Invoice.verified.txt
```

Gerçek projede bu akışı **Verify** (VerifyTests/Verify) kütüphanesi otomatikleştirir.
Önce yukarıdaki el yapımı hâlle mekanizmayı gösterin, sonra `09-VerifySnapshotTests.cs`'e geçin.

## Verify ile aynı akış (`Verify.Xunit`)

`09-VerifySnapshotTests.cs` üç şeyi gösterir:

| Test | Ders |
|---|---|
| `Render_InvoiceText_MatchesVerifiedSnapshot` | Aynı fatura metni, tek satır `Verify(rendered)` |
| `ObjectGraph_IsSerialized_AndVolatileValuesAreScrubbed` | Nesne grafiği okunaklı metne serileşir; `Guid`/`DateTime` otomatik olarak `Guid_1`/`DateTime_1` olur |
| `CustomScrubbing_RemovesMembersAndMachineSpecificValues` | `IgnoreMember(...)` ve `ScrubMachineName()` ile sözleşmeye ait olmayan değerleri temizleme |

Canlı gösterim:

```bash
# 1) Onaylanmış Verify dosyalarını silin
rm Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests/Snapshots/Verify/*.verified.txt

# 2) Testler kırılır; Verify KAYNAK klasörüne *.received.txt yazar
dotnet test Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests

# 3) İçeriği İNCELEYİN, sonra .received → .verified olarak yeniden adlandırın
cd Modules/Modul02-xUnitVeAssert/M02.XUnitBasics.Tests/Snapshots/Verify
for f in *.received.txt; do mv "$f" "${f/.received./.verified.}"; done
```

Notlar:
- `*.received.*` dosyaları `.gitignore`'da; `*.verified.*` dosyaları kaynak kontrole **girer**.
- `.gitattributes`, `*.verified.txt` için satır sonunu `lf` sabitler (Windows/macOS farkı testi kırmasın).
- Diff aracının otomatik açılması `VerifyModuleInitializer` içinde `DiffRunner.Disabled = true` ile kapalı.
  Farkı Rider/VS Code'da canlı göstermek isterseniz o satırı yorum satırı yapın.

## Sınıfta sorulacak sorular

1. `Assert.Same` ile `Assert.Equal` arasındaki fark ne? Hangi durumda hangisi?
2. `Assert.Collection` ne zaman `Assert.All`'dan daha uygundur? (Cevap: **sıra** da
   sözleşmenin parçasıysa.)
3. Bir istisna mesajını doğrulamak ne zaman doğru, ne zaman kırılganlık üretir?
4. Snapshot testi neden "körlemesine onaylanmamalı"?
