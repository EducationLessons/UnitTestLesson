using System.Net.Http.Json;

namespace M09.IntegrationApi.External;

/// <summary>Kur servisi yanıtı.</summary>
public sealed record RateResponse(string Currency, decimal Rate);

/// <summary>Kur servisi sınırı.</summary>
public interface ICurrencyClient
{
    Task<decimal> GetTryRateAsync(string currency, CancellationToken cancellationToken = default);
}

/// <summary>
/// DIŞ HTTP SERVİSİ adaptörü.
///
/// Entegrasyon testinde bu sınıfı DEĞİŞTİRMİYORUZ; onun yerine
/// WireMock.Net ile GERÇEK bir HTTP sunucusu ayağa kaldırıp
/// BaseAddress'i oraya yönlendiriyoruz. Böylece serileştirme, başlıklar,
/// durum kodları ve zaman aşımı davranışı da test kapsamında kalır.
/// </summary>
public sealed class HttpCurrencyClient(HttpClient httpClient) : ICurrencyClient
{
    public async Task<decimal> GetTryRateAsync(string currency, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"rates/{currency}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new KeyNotFoundException($"'{currency}' için kur bulunamadı.");
        }

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<RateResponse>(cancellationToken);

        return payload?.Rate ?? throw new InvalidOperationException("Kur yanıtı boş geldi.");
    }
}
