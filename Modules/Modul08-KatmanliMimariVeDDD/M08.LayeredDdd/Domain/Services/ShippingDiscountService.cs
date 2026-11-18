using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Domain.Services;

/// <summary>
/// ALAN SERVİSİ (Domain Service)
///
/// Tek bir varlığa ait OLMAYAN iş kuralları burada yaşar.
/// Kritik ayrım: alan servisi bir İŞ SONUCU üretir — altyapı işi YAPMAZ.
/// (Veritabanına yazmak, e-posta atmak alan servisinin işi değildir.)
/// </summary>
public static class ShippingDiscountService
{
    /// <summary>Bu tutarın üzerindeki siparişler kargo indirimi alır.</summary>
    public static readonly Money FreeShippingThreshold = Money.Try(2_000m);

    /// <summary>Sadık müşteriler için ek indirim oranı.</summary>
    public const decimal LoyalCustomerRate = 0.05m;

    /// <summary>
    /// Kargo indirimini hesaplar.
    /// Kural: 2000 TL üzeri siparişte kargo bedava; sadık müşteride
    /// ayrıca sipariş toplamının %5'i kadar indirim uygulanır.
    /// </summary>
    public static Money CalculateDiscount(Order order, bool isLoyalCustomer, Money shippingCost)
    {
        ArgumentNullException.ThrowIfNull(order);

        var discount = Money.Try(0m);

        if (order.Total.Amount >= FreeShippingThreshold.Amount)
        {
            discount = discount.Add(shippingCost);
        }

        if (isLoyalCustomer)
        {
            discount = discount.Add(Money.Try(order.Total.Amount * LoyalCustomerRate));
        }

        return discount;
    }
}
