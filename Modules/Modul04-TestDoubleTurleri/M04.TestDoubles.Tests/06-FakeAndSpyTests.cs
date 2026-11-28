using M04.TestDoubles.Tests.Doubles;

namespace M04.TestDoubles.Tests;

/// <summary>
/// KONU 03 — "Fake ve Spy çalışan davranış ekler"
///
///   FAKE : basitleştirilmiş ama GERÇEKTEN çalışan bir uygulama (bellek içi depo).
///   SPY  : olanları kaydeder; doğrulamayı Assert bölümü yapar.
/// </summary>
public class FakeAndSpyTests
{
    // ---- STUB ile FAKE arasındaki fark ----
    //
    // Temel fark DURUMDUR:
    //   • STUB sabit cevap verir, hiçbir şeyi hatırlamaz.
    //     StubInventory.Reserve(...) çağrıyı sessizce yutar; AvailableQuantity hep aynı sayıyı döner.
    //   • FAKE basitleştirilmiş ama GERÇEKTEN çalışan bir uygulamadır; durum tutar, iş kuralı işletir.
    //     FakeInventory.Reserve(...) stoğu gerçekten azaltır, yetersiz stokta hata fırlatır.
    //
    //                 STUB                              FAKE
    //   Amaç        : teste girdi sağlamak              gerçek bağımlılığın hafif kopyası olmak
    //   Durum       : yok, cevaplar sabit               var, çağrılar birbirini etkiler
    //   Mantık      : yok / önemsiz                     gerçek kuralın basit hali
    //   Kurulum     : tek satır                         kendi sınıfı gerekir
    //   Örnek       : "stok 0 dön"                      bellek içi repository, EF Core InMemory, FakeTimeProvider
    //   Ne zaman    : tek çağrılık senaryo              çok adımlı senaryo
    //                 ("stok yoksa sipariş reddedilir")  ("ilk sipariş stoğu tüketir, ikincisi reddedilir")
    //
    // Ortak nokta: ikisi de DURUM doğrulamasıyla kullanılır.
    // "Reserve kaç kez çağrıldı?" diye sorulmaz; çağrı doğrulaması spy/mock'un işidir.
    //
    // Pratik kural: senaryo tek bir cevap istiyorsa STUB yeterlidir.
    // "Önce X olur, sonra Y değişir" diye ilerliyorsa FAKE gerekir.
    // Bedeli: fake'in içinde mantık vardır; yanlış yazılırsa testi yanıltabilir.
    //
    // Aşağıdaki testte StubInventory kullansaydık: ilk Reserve yutulur, stok 1'de kalır,
    // ikinci sipariş de başarılı olur ve Assert.False(second.IsSuccessful) kırılırdı.

    [Fact]
    public void Place_Twice_SecondOrderFails_BecauseFakeActuallyDecrementsStock()
    {
        // FAKE kullanmanın kazandırdığı şey: DURUM.
        // Stub ile bu senaryoyu kuramazdık, çünkü stub rezervasyonu yutar.
        var inventory = new FakeInventory(new Dictionary<string, int> { ["MOUSE-01"] = 1 });
        var sut = new OrderService(
            inventory,
            new StubOrderNumberGenerator("SIP-1"),
            new SpyEmailSender(),
            new DummyAuditLog());

        var first = sut.Place("ali@ornek.com", [new OrderLine("MOUSE-01", 1, 250m)]);
        var second = sut.Place("ali@ornek.com", [new OrderLine("MOUSE-01", 1, 250m)]);

        Assert.True(first.IsSuccessful);
        Assert.False(second.IsSuccessful);
        Assert.Equal(0, inventory.AvailableQuantity("MOUSE-01"));
    }

    [Fact]
    public void Place_WhenSuccessful_SpyRecordsSingleConfirmationEmail()
    {
        var spy = new SpyEmailSender();
        var sut = new OrderService(
            new FakeInventory(new Dictionary<string, int> { ["KLAVYE-01"] = 5 }),
            new StubOrderNumberGenerator("SIP-2026-0007"),
            spy,
            new DummyAuditLog());

        sut.Place("ayse@ornek.com", [new OrderLine("KLAVYE-01", 2, 750m)]);

        // SPY'ın doğrulaması Assert bölümünde, okunaklı biçimde yapılır.
        var sent = Assert.Single(spy.Sent);
        Assert.Equal("ayse@ornek.com", sent.ToAddress);
        Assert.Equal("SIP-2026-0007", sent.OrderNumber);
    }

    [Fact]
    public void Place_WhenStockIsInsufficient_NoEmailIsSent()
    {
        var spy = new SpyEmailSender();
        var sut = new OrderService(
            new FakeInventory(new Dictionary<string, int> { ["KLAVYE-01"] = 0 }),
            new StubOrderNumberGenerator("SIP-X"),
            spy,
            new DummyAuditLog());

        sut.Place("ayse@ornek.com", [new OrderLine("KLAVYE-01", 1, 750m)]);

        // "Olmaması gereken" davranış da bir sözleşmedir.
        Assert.Empty(spy.Sent);
    }
}
