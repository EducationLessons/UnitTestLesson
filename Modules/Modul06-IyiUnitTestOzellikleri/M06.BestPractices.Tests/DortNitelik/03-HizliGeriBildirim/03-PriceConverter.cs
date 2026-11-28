namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 3 — HIZLI GERİ BİLDİRİM için ikinci örnek. Testi: aynı klasördeki 04 numaralı dosya.
///
/// Dolar fiyatını TL'ye çeviren sınıf. Kuru DIŞARIDAN bir servisten alır.
/// Kural: sonuç 2 ondalık basamağa yuvarlanır.
/// </summary>
public sealed class PriceConverter(IExchangeRateClient rates)
{
    public async Task<decimal> ToTryAsync(decimal usdAmount)
    {
        var rate = await rates.GetUsdTryRateAsync();

        return Math.Round(usdAmount * rate, 2);
    }
}

/// <summary>Kur servisi. Testin YAVAŞ bağımlılığı değiştirebilmesi için arayüz.</summary>
public interface IExchangeRateClient
{
    Task<decimal> GetUsdTryRateAsync();
}

/// <summary>
/// GERÇEK kur servisini temsil eder. Derste internete çıkmamak için ağ çağrısı
/// yerine sabit bir gecikme var; gerçek hayatta bu süre ağa, servise ve güne göre değişir.
/// </summary>
public sealed class RemoteExchangeRateClient : IExchangeRateClient
{
    public static readonly TimeSpan NetworkLatency = TimeSpan.FromMilliseconds(300);

    public async Task<decimal> GetUsdTryRateAsync()
    {
        await Task.Delay(NetworkLatency);

        return 40m;
    }
}
