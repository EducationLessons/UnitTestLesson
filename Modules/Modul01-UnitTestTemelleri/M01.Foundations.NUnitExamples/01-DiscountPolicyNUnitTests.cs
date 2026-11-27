using M01.Foundations.Domain;

namespace M01.Foundations.NUnitExamples;

/// <summary>
/// KONU 04 — "MSTest, NUnit ve xUnit" (NUnit tarafı)
///
/// AYNI davranış, `M01.Foundations.Tests/Unit/01-DiscountPolicyTests.cs` (xUnit) ve
/// `M01.Foundations.MSTestExamples/01-DiscountPolicyMSTests.cs` (MSTest) ile yan yana.
/// Karşılaştırma tablosu MSTest dosyasında.
///
/// NUnit'e özgü iki nokta:
///   1) "Constraint model": Assert.That(gerçekleşen, Is.EqualTo(beklenen)).
///      Okuması FluentAssertions'a yakındır; sıra karışıklığı yaşanmaz.
///   2) Varsayılan olarak sınıfın TEK örneği tüm testlerde paylaşılır.
///      Bu yüzden durumu alanlarda değil [SetUp] içinde sıfırlayın.
/// </summary>
[TestFixture]
[Category("Unit")]
public class DiscountPolicyNUnitTests
{
    private decimal _threshold;

    // [SetUp] ≈ xUnit constructor / MSTest [TestInitialize]
    [SetUp]
    public void SetUp() => _threshold = DiscountPolicy.Threshold;

    [Test]
    public void CalculateDiscount_WhenSubtotalIsBelowThreshold_ReturnsZero()
    {
        // Arrange
        const decimal subtotal = 999.99m;

        // Act
        var discount = DiscountPolicy.CalculateDiscount(subtotal);

        // Assert — NUnit'te önce GERÇEKLEŞEN, sonra kısıt
        Assert.That(discount, Is.EqualTo(0m));
    }

    [Test]
    public void CalculateDiscount_WhenSubtotalIsExactlyThreshold_AppliesDiscount()
    {
        var discount = DiscountPolicy.CalculateDiscount(_threshold);

        Assert.That(discount, Is.EqualTo(100m));
    }

    // [TestCase] ≈ xUnit [Theory] + [InlineData] ≈ MSTest [DataRow]
    [TestCase(1_000.00, 100.00)]
    [TestCase(2_500.00, 250.00)]
    [TestCase(999.99, 0.00)]
    public void CalculateDiscount_ReturnsExpectedAmount(double subtotal, double expected)
    {
        var discount = DiscountPolicy.CalculateDiscount((decimal)subtotal);

        Assert.That(discount, Is.EqualTo((decimal)expected));
    }

    [Test]
    public void CalculateDiscount_WhenSubtotalIsNegative_ThrowsArgumentOutOfRange()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => DiscountPolicy.CalculateDiscount(-1m));

        Assert.That(exception!.ParamName, Is.EqualTo("subtotal"));
    }
}
