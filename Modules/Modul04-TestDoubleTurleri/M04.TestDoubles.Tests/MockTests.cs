using M04.TestDoubles.Tests.Doubles;

namespace M04.TestDoubles.Tests;

/// <summary>
/// KONU 04 — "Mock giden bir etkileşimi doğrular"
///
/// Bir yan etki DURUM veya DÖNÜŞ DEĞERİ ile gözlemlenemiyorsa mock kullanın:
///   • e-posta gönderildi mi?
///   • mesaj yayınlandı mı?
///   • ödeme ağ geçidi çağrıldı mı?
///
/// Bunlar sistemin DIŞINA çıkan, iş açısından ANLAMLI etkileşimlerdir.
/// "Repository.GetById 2 kez çağrıldı mı?" ise anlamlı değildir — uygulama detayıdır.
/// </summary>
public class MockTests
{
    [Fact]
    public void Place_WhenSuccessful_SendsExactlyOneConfirmationEmail()
    {
        // Arrange — beklentiyi ÖNCEDEN kuruyoruz. Mock'un imzası budur.
        var mockEmail = new MockEmailSender(
            expectedAddress: "mehmet@ornek.com",
            expectedOrderNumber: "SIP-2026-0042");

        var sut = new OrderService(
            new FakeInventory(new Dictionary<string, int> { ["MONITOR-27"] = 3 }),
            new StubOrderNumberGenerator("SIP-2026-0042"),
            mockEmail,
            new DummyAuditLog());

        // Act
        var result = sut.Place("mehmet@ornek.com", [new OrderLine("MONITOR-27", 1, 5_000m)]);

        // Assert
        Assert.True(result.IsSuccessful);
        mockEmail.Verify(); // ← davranış doğrulaması
    }

    [Fact]
    public void Place_WhenValidationFails_NeverCallsEmailSender()
    {
        var mockEmail = new MockEmailSender("kimse@ornek.com", "SIP-YOK");

        var sut = new OrderService(
            StubInventory.Unlimited(),
            new StubOrderNumberGenerator("SIP-YOK"),
            mockEmail,
            new DummyAuditLog());

        sut.Place("kimse@ornek.com", []);

        mockEmail.VerifyNeverCalled();
    }
}
