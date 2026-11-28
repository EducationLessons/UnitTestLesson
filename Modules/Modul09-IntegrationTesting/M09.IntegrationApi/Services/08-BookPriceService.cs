using M09.IntegrationApi.External;

namespace M09.IntegrationApi.Services;

/// <summary>Kitap fiyatını yabancı para birimine çevirir.</summary>
public interface IBookPriceService
{
    /// <summary>Kitap yoksa null döner. Kur servisi hataları çağırana aynen iletilir.</summary>
    Task<PriceInCurrencyResponse?> GetPriceAsync(int bookId, string currency, CancellationToken cancellationToken = default);
}

/// <summary>
/// Kural: fiyat = TL fiyatı / kur, 2 ondalık basamağa yuvarlanır.
/// Kur DIŞ servisten gelir (ICurrencyClient).
/// </summary>
public sealed class BookPriceService(IBookService books, ICurrencyClient currencyClient) : IBookPriceService
{
    public async Task<PriceInCurrencyResponse?> GetPriceAsync(
        int bookId, string currency, CancellationToken cancellationToken = default)
    {
        var book = await books.GetByIdAsync(bookId, cancellationToken);

        if (book is null)
        {
            return null;
        }

        var rate = await currencyClient.GetTryRateAsync(currency, cancellationToken);

        return new PriceInCurrencyResponse(
            book.Id, currency.ToUpperInvariant(), decimal.Round(book.PriceTry / rate, 2));
    }
}
