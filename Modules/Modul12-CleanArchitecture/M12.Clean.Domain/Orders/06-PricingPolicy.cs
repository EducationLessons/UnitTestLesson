namespace M12.Clean.Domain.Orders;

public readonly record struct OrderTotals(decimal Subtotal, decimal Discount, decimal ShippingFee, decimal Total);

/// <summary>
/// K3 + K4 — Fiyatlandırma kuralları. SAF FONKSİYON: veritabanı yok, saat yok, bağımlılık yok.
/// Katmanlı mimaride aynı hesap için 6 mock gerekiyordu; burada tek satırlık bir çağrı yeterli.
/// </summary>
public static class PricingPolicy
{
    public const decimal VipDiscountRate = 0.10m;
    public const decimal FreeShippingThreshold = 500m;
    public const decimal StandardShippingFee = 50m;

    public static OrderTotals Calculate(decimal subtotal, bool isVip)
    {
        var discount = isVip ? Math.Round(subtotal * VipDiscountRate, 2) : 0m;
        var afterDiscount = subtotal - discount;
        var shipping = afterDiscount >= FreeShippingThreshold ? 0m : StandardShippingFee;
        return new OrderTotals(subtotal, discount, shipping, afterDiscount + shipping);
    }
}
