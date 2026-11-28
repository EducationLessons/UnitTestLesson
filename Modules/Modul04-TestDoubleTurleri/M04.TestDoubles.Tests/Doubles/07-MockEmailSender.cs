using M04.TestDoubles.Ports;

namespace M04.TestDoubles.Tests.Doubles;

/// <summary>
/// MOCK — "beklentiyi bilen ve kendini doğrulayan".
///
/// Mock, hangi çağrının kaç kez ve hangi argümanlarla yapılacağını ÖNCEDEN bilir;
/// Verify() çağrıldığında beklentiyi kendisi doğrular.
///
/// Bunu ELLE yazıyoruz ki Moq'un (Modül 05) aslında ne ürettiğini görün.
/// Gerçek projede bu sınıfı yazmazsınız; Moq/NSubstitute üretir.
///
/// Mock'u yalnızca İŞ SONUCU açısından anlamlı sınırlarda kullanın:
/// e-posta gönderimi, mesaj yayınlama, ödeme çağrısı gibi.
/// </summary>
public sealed class MockEmailSender(string expectedAddress, string expectedOrderNumber) : IEmailSender
{
    private readonly List<(string ToAddress, string OrderNumber)> _calls = [];

    public void SendOrderConfirmation(string toAddress, string orderNumber) =>
        _calls.Add((toAddress, orderNumber));

    /// <summary>Beklentiyi doğrular: tam 1 çağrı, beklenen argümanlarla. Karşılanmazsa hata fırlatır.</summary>
    public void Verify()
    {
        if (_calls.Count != 1 || _calls[0] != (expectedAddress, expectedOrderNumber))
        {
            throw new InvalidOperationException(
                $"Beklenen: 1 kez ({expectedAddress}, {expectedOrderNumber}). " +
                $"Gerçekleşen: [{string.Join(", ", _calls)}].");
        }
    }

    /// <summary>Hiç çağrılmamış olmasını doğrular.</summary>
    public void VerifyNeverCalled()
    {
        if (_calls.Count != 0)
        {
            throw new InvalidOperationException(
                $"SendOrderConfirmation hiç çağrılmamalıydı ama {_calls.Count} kez çağrıldı.");
        }
    }
}
