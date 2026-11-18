namespace M05.TestableDesign.Domain;

/// <summary>Para: tutar + para birimi. Değer nesnesi (value object).</summary>
public readonly record struct Money(decimal Amount, string Currency)
{
    public static Money Try(decimal amount) => new(amount, "TRY");

    public Money Subtract(Money other)
    {
        if (Currency != other.Currency)
        {
            throw new InvalidOperationException(
                $"Farklı para birimleri çıkarılamaz: {Currency} / {other.Currency}");
        }

        return this with { Amount = Amount - other.Amount };
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
