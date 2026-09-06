using M01.Foundations.Domain;

namespace M01.Foundations.Tests.Unit;

/// <summary>
/// KONU 01 — "Unit Test, Tanımı"
///
/// Bir unit test:
///   • TEK bir gözlemlenebilir davranışı doğrular (tek bir metodu değil!),
///   • deterministiktir (aynı girdi → aynı sonuç),
///   • ağ / veritabanı / saat / paylaşılan duruma bağlı değildir,
///   • milisaniyeler içinde sonuç döner.
///
/// Aşağıdaki testlerin hiçbirinde "Arrange" adımı bir altyapı kurmuyor.
/// İşte "hızlı geri bildirim" bundan geliyor.
/// </summary>
[Trait("Kapsam", "Unit")]
public class DiscountPolicyTests
{
    [Fact]
    public void CalculateDiscount_WhenSubtotalIsBelowThreshold_ReturnsZero()
    {
        // Arrange — minimum durum
        const decimal subtotal = 999.99m;

        // Act — sistem üzerinde TEK bir eylem
        var discount = DiscountPolicy.CalculateDiscount(subtotal);

        // Assert — gözlemlenebilir sonuç
        Assert.Equal(0m, discount);
    }

    [Fact]
    public void CalculateDiscount_WhenSubtotalIsExactlyThreshold_AppliesDiscount()
    {
        // Sınır değeri (boundary) ayrı bir test hak eder:
        // ">" ile ">=" karışıklığı en sık yapılan hatalardan biridir.
        var discount = DiscountPolicy.CalculateDiscount(DiscountPolicy.Threshold);

        Assert.Equal(100m, discount);
    }

    [Fact]
    public void CalculateDiscount_WhenSubtotalIsAboveThreshold_AppliesTenPercent()
    {
        var discount = DiscountPolicy.CalculateDiscount(2_500m);

        Assert.Equal(250m, discount);
    }

    [Fact]
    public void CalculateDiscount_WhenSubtotalIsNegative_ThrowsArgumentOutOfRange()
    {
        // Hata yolu da bir davranıştır ve test edilmelidir.
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => DiscountPolicy.CalculateDiscount(-1m));

        // ParamName'i yalnızca çağıran taraf ona güveniyorsa doğrula.
        Assert.Equal("subtotal", exception.ParamName);
    }

    [Fact]
    public void CalculateDiscount_IsDeterministic()
    {
        // Determinizm: aynı girdi 1000 kez de çalıştırılsa aynı sonucu vermeli.
        // (Gerçek projede bu testi yazmazsınız; burada kavramı göstermek için var.)
        var results = Enumerable.Range(0, 1_000)
            .Select(_ => DiscountPolicy.CalculateDiscount(1_234.56m))
            .Distinct()
            .ToList();

        Assert.Single(results);
    }
}
