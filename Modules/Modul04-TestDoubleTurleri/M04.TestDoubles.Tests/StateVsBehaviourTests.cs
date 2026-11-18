using M04.TestDoubles.Tests.Doubles;

namespace M04.TestDoubles.Tests;

/// <summary>
/// KONU 05 — "Durum ve davranış doğrulaması farklı sorulara cevap verir"
///
///   DURUM (state)      : ne DEĞİŞTİ?      → inventory.AvailableQuantity() == 0
///   ÇIKTI (output)     : ne DÖNDÜ?        → result.OrderNumber == "SIP-1"
///   DAVRANIŞ (behavior): hangi ETKİLEŞİM oldu? → email gönderildi mi?
///
/// VARSAYILAN TERCİH: durum/çıktı. Bunlar sistemin dışarıya verdiği SÖZDÜR
/// ve iç yapıyı refactor ettiğinizde kırılmazlar.
/// Davranış doğrulamasını yalnızca başka türlü gözlemleyemediğinizde kullanın.
/// </summary>
public class StateVsBehaviourTests
{
    [Fact]
    public void Place_VerifiedThreeWays()
    {
        var inventory = new FakeInventory(new Dictionary<string, int> { ["KLAVYE-01"] = 4 });
        var spy = new SpyEmailSender();
        var sut = new OrderService(
            inventory, new StubOrderNumberGenerator("SIP-9"), spy, new DummyAuditLog());

        var result = sut.Place("ali@ornek.com", [new OrderLine("KLAVYE-01", 3, 750m)]);

        // 1) ÇIKTI doğrulaması — en sağlam, ilk tercih.
        Assert.True(result.IsSuccessful);
        Assert.Equal("SIP-9", result.OrderNumber);

        // 2) DURUM doğrulaması — yine sağlam.
        Assert.Equal(1, inventory.AvailableQuantity("KLAVYE-01"));

        // 3) DAVRANIŞ doğrulaması — yalnızca gözlemlenemeyen etki için.
        Assert.Single(spy.Sent);
    }

    [Fact]
    public void Total_NeedsNoDoublesAtAll()
    {
        // En iyi test, hiçbir double'a ihtiyaç duymayan testtir.
        // Saf fonksiyonları bu yüzden ayırmak (Modül 05: test edilebilir tasarım) değerlidir.
        var total = OrderService.Total(
        [
            new OrderLine("KLAVYE-01", 2, 750m),
            new OrderLine("MOUSE-01", 1, 250m),
        ]);

        Assert.Equal(1_750m, total);
    }
}
