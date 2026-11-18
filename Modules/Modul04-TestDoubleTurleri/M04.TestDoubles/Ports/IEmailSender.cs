namespace M04.TestDoubles.Ports;

/// <summary>
/// E-posta gönderimi: SÜREÇ DIŞI, GÖZLEMLENEMEYEN bir yan etki.
/// Dönüş değeri veya durum değişikliği ile doğrulanamaz — bu yüzden
/// bu sınır için MOCK (davranış doğrulaması) meşrudur.
/// </summary>
public interface IEmailSender
{
    void SendOrderConfirmation(string toAddress, string orderNumber);
}
