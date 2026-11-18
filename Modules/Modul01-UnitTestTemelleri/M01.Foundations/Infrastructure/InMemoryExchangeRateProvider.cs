using M01.Foundations.Ports;

namespace M01.Foundations.Infrastructure;

/// <summary>
/// Basit, gerçeğe yakın ama süreç-içi (in-process) bir uygulama.
/// Gerçek projede burada HttpClient olurdu.
///
/// Bu sınıf, "entegrasyon testi" örneğimizde iki gerçek bileşenin
/// (PricingService + bu sağlayıcı) birlikte çalıştığını göstermek için var.
/// </summary>
public sealed class InMemoryExchangeRateProvider(IReadOnlyDictionary<string, decimal> rates)
    : IExchangeRateProvider
{
    private readonly IReadOnlyDictionary<string, decimal> _rates = rates;

    public Task<decimal> GetTryRateAsync(string currency, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _rates.TryGetValue(currency, out var rate)
            ? Task.FromResult(rate)
            : throw new KeyNotFoundException($"'{currency}' için kur tanımlı değil.");
    }
}
