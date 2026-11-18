using M05.TestableDesign.Domain;

namespace M05.TestableDesign.Tests.Builders;

/// <summary>
/// KONU 04 — "Test verisini bilinçli kur": BUILDER deseni.
///
/// Builder, GÜVENLİ VARSAYILANLAR verir; test yalnızca senaryo için
/// ÖNEMLİ OLAN alanı değiştirir. Böylece testi okuyan kişi,
/// "burada önemli olan tek şey son kullanma tarihiymiş" diye anlar.
/// </summary>
public sealed class CouponBuilder
{
    private string _code = "BAHAR10";
    private decimal _rate = 0.10m;
    private DateTimeOffset _expiresAt = new(2026, 12, 31, 23, 59, 59, TimeSpan.Zero);

    public CouponBuilder WithCode(string code) { _code = code; return this; }

    public CouponBuilder WithRate(decimal rate) { _rate = rate; return this; }

    public CouponBuilder ExpiringAt(DateTimeOffset expiresAt) { _expiresAt = expiresAt; return this; }

    /// <summary>Süresi dolmuş kupon senaryosu için okunaklı kısayol.</summary>
    public CouponBuilder AlreadyExpired() =>
        ExpiringAt(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));

    public Coupon Build() => new(_code, _rate, _expiresAt);
}

/// <summary>
/// OBJECT MOTHER deseni: isimlendirilmiş, kanonik örnekler.
/// Builder "nasıl kurulur"u, Object Mother "hangi senaryo"yu anlatır.
/// İkisi birlikte çok iyi çalışır.
/// </summary>
public static class Coupons
{
    public static Coupon TenPercentValid() => new CouponBuilder().Build();

    public static Coupon TenPercentExpired() => new CouponBuilder().AlreadyExpired().Build();

    public static Coupon HalfPrice() => new CouponBuilder().WithCode("YARIYIL50").WithRate(0.50m).Build();
}
