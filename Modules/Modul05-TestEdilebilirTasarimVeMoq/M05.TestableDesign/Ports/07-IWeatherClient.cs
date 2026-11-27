using System.Net.Http.Json;

namespace M05.TestableDesign.Ports;

/// <summary>Hava durumu yanıtı.</summary>
public sealed record WeatherSnapshot(string City, decimal TemperatureCelsius);

/// <summary>
/// KONU 11 — "HttpClient'ı handler sınırında taklit et"
///
/// HttpClient'ın KENDİSİNİ mock'lamayın (sealed olmayan ama davranışı karmaşık bir sınıf).
/// Doğru sınır <see cref="HttpMessageHandler"/>'dır: orada durum kodu, başlık,
/// gövde, gecikme ve hataları tam kontrol edebilirsiniz.
///
/// Bu sınıf HttpClient'ı DIŞARIDAN alır — böylece testte sahte handler'lı
/// bir HttpClient enjekte edebiliriz.
/// </summary>
public sealed class WeatherClient(HttpClient httpClient)
{
    public async Task<WeatherSnapshot> GetAsync(string city, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);

        // URI kurulumu da davranışın parçasıdır; testte doğrulanabilir olmalı.
        using var response = await httpClient.GetAsync(
            $"weather?city={Uri.EscapeDataString(city)}", cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<WeatherSnapshot>(cancellationToken)
               ?? throw new InvalidOperationException("Hava durumu yanıtı boş geldi.");
    }
}
