using M04.TestDoubles.Ports;

namespace M04.TestDoubles.Tests.Doubles;

/// <summary>
/// SPY — "olanları kaydeden".
///
/// Spy, çağrıları KAYDEDER; doğrulamayı testin Assert bölümü yapar.
/// Mock'tan farkı: beklentiyi ÖNCEDEN kurmaz, SONRADAN inceler.
/// Bu, testin Arrange–Act–Assert akışını bozmaz ve okunması kolaydır.
/// </summary>
public sealed class SpyEmailSender : IEmailSender
{
    private readonly List<(string ToAddress, string OrderNumber)> _sent = [];

    /// <summary>Gönderilen e-postaların kaydı.</summary>
    public IReadOnlyList<(string ToAddress, string OrderNumber)> Sent => _sent;

    public void SendOrderConfirmation(string toAddress, string orderNumber) =>
        _sent.Add((toAddress, orderNumber));
}
