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
    // ---- SPY ile MOCK arasındaki fark ----
    //
    // İkisi de giden bir etkileşimi doğrular ("e-posta gönderildi mi?").
    // Fark: beklentinin NEREDE tanımlandığı ve doğrulamayı KİMİN yaptığıdır.
    //   • SPY sadece KAYDEDER; neyin doğru olduğunu bilmez.
    //     Doğrulamayı test, Assert bölümünde kendisi yazar:
    //         var sent = Assert.Single(spy.Sent);
    //         Assert.Equal("ayse@ornek.com", sent.ToAddress);
    //   • MOCK beklentiyi ÖNCEDEN bilir; Arrange'da kurulur, Verify() çağrısında kendini doğrular:
    //         var mockEmail = new MockEmailSender("mehmet@ornek.com", "SIP-2026-0042");
    //         ...
    //         mockEmail.Verify();
    //     Assert satırı neyin kontrol edildiğini söylemez; okuyucu Arrange'a dönmek zorunda kalır.
    //
    //                          SPY                                MOCK
    //   Beklenti             : yok, sadece kayıt                  önceden kurulur (Arrange)
    //   Doğrulamayı kim yapar: test (Assert)                      mock (Verify())
    //   AAA akışı            : korunur                            beklenti Arrange'a kayar
    //   Hata mesajı          : xUnit assert mesajı                mock'un kendi mesajı
    //   Esneklik             : kayda istenen her soru sorulabilir sadece kurulan beklenti kontrol edilir
    //   Tipik araç           : elle yazılır                       Moq, NSubstitute
    //
    // Moq iki stili de destekler (Modül 05):
    //   Mock stili: mock.Setup(x => x.SendOrderConfirmation("mehmet@ornek.com", "SIP-1")).Verifiable();
    //               ... mock.Verify();
    //   Spy stili : ... mock.Verify(x => x.SendOrderConfirmation("mehmet@ornek.com", "SIP-1"), Times.Once);
    // Bugün Moq/NSubstitute ile yazılan testlerin çoğu aslında spy stilidir: önce Act, sonra Verify/Received.
    //
    // Ortak nokta: ikisi de DAVRANIŞ doğrulamasıdır. Yalnızca durum/dönüş değeriyle gözlemlenemeyen,
    // sistemin dışına çıkan anlamlı etkileşimlerde kullanılır (e-posta, mesaj yayınlama, ödeme çağrısı).
    //
    // Pratik kural: varsayılan tercih SPY'dır; test okunaklı kalır, AAA bozulmaz.
    // MOCK, beklentinin kendisi testin konusu olduğunda anlamlıdır:
    // "bu çağrı tam bir kez, tam bu argümanlarla yapılmalı, başka hiçbir şey olmamalı".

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
