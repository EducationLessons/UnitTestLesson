using M12.Clean.Domain.Common;

namespace M12.Clean.Domain.Orders;

/// <summary>Sipariş satırı. Yalnızca Order aggregate'i oluşturabilir (internal constructor).</summary>
public sealed class OrderLine
{
    public const int MaxQuantity = 10;

    public int ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;

    internal OrderLine(int productId, int quantity, decimal unitPrice)
    {
        // K1 — adet kuralı satırın kendisinde
        if (quantity < 1 || quantity > MaxQuantity)
            throw new DomainException($"Adet 1 ile {MaxQuantity} arasında olmalıdır.");

        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    // EF Core için
    private OrderLine() { }
}
