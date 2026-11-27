namespace M01.Foundations.Domain;

/// <summary>
/// Sepet: satırları toplar ve indirim politikasını uygular.
/// Dikkat: burada da hiçbir dış bağımlılık yok — hâlâ "unit" seviyesindeyiz.
/// </summary>
public sealed class Cart
{
    private readonly List<CartLine> _lines = [];

    /// <summary>Sepetteki satırların salt-okunur görünümü.</summary>
    public IReadOnlyList<CartLine> Lines => _lines;

    /// <summary>Sepete satır ekler. Aynı ürün kodu tekrar eklenirse adetler birleşir.</summary>
    public void Add(CartLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (line.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(line), line.Quantity, "Adet en az 1 olmalıdır.");
        }

        var existingIndex = _lines.FindIndex(x => x.ProductCode == line.ProductCode);
        if (existingIndex >= 0)
        {
            var existing = _lines[existingIndex];
            _lines[existingIndex] = existing with { Quantity = existing.Quantity + line.Quantity };
            return;
        }

        _lines.Add(line);
    }

    /// <summary>İndirim öncesi ara toplam.</summary>
    public decimal Subtotal() => _lines.Sum(x => x.LineTotal);

    /// <summary>İndirim düşülmüş ödenecek tutar.</summary>
    public decimal Total() => Subtotal() - DiscountPolicy.CalculateDiscount(Subtotal());
}
