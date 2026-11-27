using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 07 — "Aralık ve tip assert'leri sınırları korur"
///
/// • InRange / NotInRange : geçerli değer alanını (domain) tarif eder.
/// • IsType               : TAM tip eşleşmesi (alt sınıflar kabul edilmez).
/// • IsAssignableFrom     : "bu tipe atanabilir mi?" (alt sınıflar kabul edilir).
///
/// UYARI: Çalışma zamanı tipi sözleşmenin parçası değilse, tip yerine
/// DAVRANIŞ assert'i yazmak daha sağlamdır.
/// </summary>
public class RangeAndTypeAssertionTests
{
    [Fact]
    public void IncreasePriceByPercent_KeepsPriceWithinExpectedRange()
    {
        var product = new Product("MONITOR-27", "27\" Monitör", 5_000m, 3);

        product.IncreasePriceByPercent(10m);

        // InRange kapsayıcıdır (inclusive): 5500 hem alt hem üst sınıra dahil.
        Assert.InRange(product.Price, 5_400m, 5_600m);
        Assert.NotInRange(product.Price, 0m, 5_000m);
    }

    [Fact]
    public void Create_WithEmailChannel_ReturnsEmailNotification()
    {
        var notification = NotificationFactory.Create("ali@ornek.com", "email");

        // IsType<T> hem tipi doğrular hem de dönüştürülmüş nesneyi verir.
        var email = Assert.IsType<EmailNotification>(notification);
        Assert.Equal("Siparişiniz hazırlanıyor", email.Subject);

        // Farklı bir alt tip OLMADIĞINI da söyleyebiliriz.
        Assert.IsNotType<SmsNotification>(notification);
    }

    [Fact]
    public void Create_ReturnsSomethingAssignableToNotification()
    {
        var notification = NotificationFactory.Create("0555 000 00 00", "sms");

        // Sözleşme "bir Notification döner" ise IsAssignableFrom daha doğrudur:
        // yarın yeni bir alt tip eklenirse test kırılmaz.
        Assert.IsAssignableFrom<Notification>(notification);
    }

    [Fact]
    public void Create_WithUnknownChannel_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => NotificationFactory.Create("ali@ornek.com", "guvercin"));

        Assert.Equal("channel", exception.ParamName);
    }
}
