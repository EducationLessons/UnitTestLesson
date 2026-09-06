namespace M01.Foundations.Ports;

/// <summary>
/// PORT (sınır/boundary) arayüzü.
///
/// Kur bilgisi gerçek hayatta bir HTTP servisinden gelir: yavaştır, her an
/// değişir, çevrimdışıyken çalışmaz. Yani DETERMİNİSTİK DEĞİLDİR.
/// Bu yüzden onu bir arayüzün arkasına alıyoruz — buna "seam" (dikiş yeri) denir.
///
/// - Unit test: bu arayüzün sahte (test double) bir uygulamasını kullanır.
/// - Integration test: gerçek HTTP uygulamasını kullanır.
/// </summary>
public interface IExchangeRateProvider
{
    /// <summary>1 birim <paramref name="currency"/> kaç TL eder?</summary>
    Task<decimal> GetTryRateAsync(string currency, CancellationToken cancellationToken = default);
}
