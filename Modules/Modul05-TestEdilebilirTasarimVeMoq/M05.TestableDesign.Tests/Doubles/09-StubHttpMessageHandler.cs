using System.Net;

namespace M05.TestableDesign.Tests.Doubles;

/// <summary>
/// KONU 11 — "HttpClient'ı handler sınırında taklit et"
///
/// HttpMessageHandler, HttpClient'ın ARKASINDAKİ gerçek sınırdır.
/// Burayı değiştirerek durum kodu, başlık, gövde, gecikme ve hataları
/// tamamen kontrol edebiliriz — hem de gerçek bir sunucu ayağa kaldırmadan.
///
/// Daha zengin senaryolar (istek eşleştirme, senaryo durumu, gecikme enjeksiyonu)
/// gerektiğinde WireMock.Net kullanın — bkz. Modül 09.
/// </summary>
public sealed class StubHttpMessageHandler(
    Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    private readonly List<HttpRequestMessage> _requests = [];

    /// <summary>Gelen istekleri kaydeder — bu yönüyle aynı zamanda bir SPY'dır.</summary>
    public IReadOnlyList<HttpRequestMessage> Requests => _requests;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request);
        return Task.FromResult(responder(request));
    }

    /// <summary>Sabit JSON gövdesi döndüren kısayol.</summary>
    public static StubHttpMessageHandler Json(HttpStatusCode statusCode, string json) =>
        new(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        });
}
