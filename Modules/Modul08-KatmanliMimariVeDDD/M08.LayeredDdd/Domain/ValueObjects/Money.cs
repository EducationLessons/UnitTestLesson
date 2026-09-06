namespace M08.LayeredDdd.Domain.ValueObjects;

/// <summary>
/// DEĞER NESNESİ (Value Object)
///
/// Özellikleri:
///   • KİMLİĞİ YOKTUR: iki Money, alanları aynıysa aynıdır (yapısal eşitlik).
///   • DEĞİŞTİRİLEMEZ (immutable): işlemler YENİ nesne döndürür.
///   • KENDİNİ DOĞRULAR: geçersiz bir Money hiç oluşturulamaz.
///
/// Test odağı: YAPISAL EŞİTLİK ve DOĞRULAMA.
/// </summary>
public readonly record struct Money
{
    public decimal Amount { get; }

    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Para tutarı negatif olamaz.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new ArgumentException("Para birimi 3 harfli ISO kodu olmalıdır.", nameof(currency));
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.ToUpperInvariant();
    }

    public static Money Zero(string currency) => new(0m, currency);

    public static Money Try(decimal amount) => new(amount, "TRY");

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(factor);
        return new Money(Amount * factor, Currency);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency)
        {
            throw new InvalidOperationException(
                $"Farklı para birimleri toplanamaz: {Currency} / {other.Currency}");
        }
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
