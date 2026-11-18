namespace M05.TestableDesign.Domain;

/// <summary>İndirim kuponu.</summary>
public sealed record Coupon(string Code, decimal DiscountRate, DateTimeOffset ExpiresAt)
{
    /// <summary>
    /// Kupon verilen ANDA geçerli mi?
    /// Dikkat: "şu an"ı içeriden okumuyoruz, DIŞARIDAN alıyoruz.
    /// Bu küçük tercih, sınıfı test edilebilir yapan şeyin ta kendisidir.
    /// </summary>
    public bool IsValidAt(DateTimeOffset instant) => instant < ExpiresAt;
}
