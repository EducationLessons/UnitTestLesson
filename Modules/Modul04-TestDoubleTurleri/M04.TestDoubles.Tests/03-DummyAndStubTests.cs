using M04.TestDoubles.Ports;
using M04.TestDoubles.Tests.Doubles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace M04.TestDoubles.Tests;

/// <summary>
/// KONU 02 — "Dummy ve Stub girdi sağlar"
///
///   DUMMY : geçilir ama kullanılmaz (parametreyi doldurur).
///   STUB  : sorguya hazır cevap verir (senaryonun girdisini kurar).
/// </summary>
public class DummyAndStubTests
{
    private static readonly IReadOnlyList<OrderLine> OneKeyboard =
        [new OrderLine("KLAVYE-01", 1, 750m)];

    [Fact]
    public void Place_WhenStockIsSufficient_Succeeds()
    {
        // Arrange
        // • IInventory  → STUB: "stok var" senaryosunu kuruyor.
        // • IOrderNumber→ STUB: deterministik numara veriyor.
        // • IEmailSender→ SPY : bu testte doğrulamıyoruz ama bir şey gerekiyor.
        // • IAuditLog   → DUMMY: senaryoyla hiç ilgisi yok.
        var inventory = new StubInventory(new Dictionary<string, int> { ["KLAVYE-01"] = 5 });
        var numbers = new StubOrderNumberGenerator("SIP-2026-0001");
        var email = new SpyEmailSender();
        IAuditLog dummyAudit = new DummyAuditLog();

        var sut = new OrderService(inventory, numbers, email, dummyAudit);

        // Act
        var result = sut.Place("ali@ornek.com", OneKeyboard);

        // Assert — DURUM/ÇIKTI doğrulaması. Dummy'ye hiç dokunmuyoruz.
        Assert.True(result.IsSuccessful);
        Assert.Equal("SIP-2026-0001", result.OrderNumber);
        Assert.Null(result.FailureReason);
    }

    [Fact]
    public void Place_WhenStockIsInsufficient_FailsWithReason()
    {
        // Stub'ın gücü: tek satırla "stok yok" senaryosunu kuruyoruz.
        var inventory = new StubInventory(new Dictionary<string, int> { ["KLAVYE-01"] = 0 });
        var sut = new OrderService(
            inventory,
            new StubOrderNumberGenerator("SIP-X"),
            new SpyEmailSender(),
            new DummyAuditLog());

        var result = sut.Place("ali@ornek.com", OneKeyboard);

        Assert.False(result.IsSuccessful);
        Assert.Contains("KLAVYE-01", result.FailureReason);
    }

    [Fact]
    public void Place_WithEmptyLines_FailsBeforeTouchingAnyCollaborator()
    {
        // Hiçbir işbirlikçiye ihtiyaç yok → hepsi Dummy olabilir.
        var sut = new OrderService(
            StubInventory.Unlimited(),
            new StubOrderNumberGenerator("SIP-X"),
            new SpyEmailSender(),
            new DummyAuditLog());

        var result = sut.Place("ali@ornek.com", []);

        Assert.False(result.IsSuccessful);
        Assert.Equal("Sipariş en az bir satır içermelidir.", result.FailureReason);
    }

    // ---- ILogger<T> için hazır DUMMY: NullLogger<T>.Instance ----
    // Kendi dummy sınıfını yazmana gerek yok; log çağrıları sessizce yutulur.

    private sealed class Greeter(ILogger<Greeter> logger)
    {
        public string Greet(string name)
        {
            logger.LogInformation("Selamlanıyor: {Name}", name);
            return $"Merhaba {name}";
        }
    }

    [Fact]
    public void Greet_WithNullLoggerDummy_ReturnsGreeting()
    {
        var sut = new Greeter(NullLogger<Greeter>.Instance);

        var result = sut.Greet("Ali");

        // Logger'a hiç bakmıyoruz: testin konusu selamlama, loglama değil.
        Assert.Equal("Merhaba Ali", result);
    }
}