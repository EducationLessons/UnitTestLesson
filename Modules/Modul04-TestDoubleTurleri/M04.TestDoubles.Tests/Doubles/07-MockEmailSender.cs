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
public sealed class MockEmailSender : IEmailSender
{
    private readonly string _expectedAddress;
    private readonly string _expectedOrderNumber;
    private int _callCount;
    private (string ToAddress, string OrderNumber)? _actual;

    public MockEmailSender(string expectedAddress, string expectedOrderNumber)
    {
        _expectedAddress = expectedAddress;
        _expectedOrderNumber = expectedOrderNumber;
    }

    public void SendOrderConfirmation(string toAddress, string orderNumber)
    {
        _callCount++;
        _actual = (toAddress, orderNumber);
    }

    /// <summary>Beklentiyi doğrular; karşılanmazsa açıklayıcı bir hata fırlatır.</summary>
    public void Verify()
    {
        if (_callCount != 1)
        {
            throw new InvalidOperationException(
                $"SendOrderConfirmation tam 1 kez beklenirken {_callCount} kez çağrıldı.");
        }

        if (_actual != (_expectedAddress, _expectedOrderNumber))
        {
            throw new InvalidOperationException(
                $"Beklenen ({_expectedAddress}, {_expectedOrderNumber}), " +
                $"gerçekleşen ({_actual?.ToAddress}, {_actual?.OrderNumber}).");
        }
    }

    /// <summary>Hiç çağrılmamış olmasını doğrular.</summary>
    public void VerifyNeverCalled()
    {
        if (_callCount != 0)
        {
            throw new InvalidOperationException(
                $"SendOrderConfirmation hiç çağrılmamalıydı ama {_callCount} kez çağrıldı.");
        }
    }
}
