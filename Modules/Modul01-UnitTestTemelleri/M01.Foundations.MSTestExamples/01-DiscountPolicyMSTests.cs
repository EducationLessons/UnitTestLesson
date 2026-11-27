using M01.Foundations.Domain;

namespace M01.Foundations.MSTestExamples;

/// <summary>
/// KONU 04 — "MSTest, NUnit ve xUnit" (MSTest tarafı)
///
/// AYNI davranış, `M01.Foundations.Tests/Unit/01-DiscountPolicyTests.cs` (xUnit) ve
/// `M01.Foundations.NUnitExamples/01-DiscountPolicyNUnitTests.cs` (NUnit) ile yan yana:
///
///   Kavram              xUnit                     MSTest                         NUnit
///   ------------------  ------------------------  -----------------------------  -----------------------
///   Test sınıfı         (işaret yok)              [TestClass]                    [TestFixture] (opsiyonel)
///   Tek örnek           [Fact]                    [TestMethod]                   [Test]
///   Parametreli         [Theory] + [InlineData]   [TestMethod] + [DataRow]       [TestCase]
///   Her test öncesi     constructor               [TestInitialize]               [SetUp]
///   Her test sonrası    IDisposable.Dispose       [TestCleanup]                  [TearDown]
///   Sınıf başına bir    IClassFixture&lt;T&gt;         [ClassInitialize] (static)     [OneTimeSetUp]
///   Kategori            [Trait("k","v")]          [TestCategory("v")]            [Category("v")]
///   Eşitlik             Assert.Equal(bek, ger)    Assert.AreEqual(bek, ger)      Assert.That(ger, Is.EqualTo(bek))
///   İstisna             Assert.Throws&lt;T&gt;          Assert.ThrowsExactly&lt;T&gt;       Assert.Throws&lt;T&gt;
///
/// ÖNEMLİ FARK: xUnit her test için sınıfın YENİ bir örneğini oluşturur.
/// MSTest de varsayılan olarak her test için yeni örnek oluşturur; NUnit ise
/// varsayılan olarak TÜM testler için TEK örnek kullanır (alanlarda durum taşımayın!).
///
/// Seçim framework'ün "daha iyi" olmasıyla değil; ekosistem, ekip alışkanlığı ve
/// runner/platform gereksinimleriyle yapılır.
/// </summary>
[TestClass]
[TestCategory("Unit")]
public class DiscountPolicyMSTests
{
    // [TestInitialize] ≈ xUnit constructor: her testten ÖNCE çalışır.
    private decimal _threshold;

    [TestInitialize]
    public void SetUp() => _threshold = DiscountPolicy.Threshold;

    [TestMethod]
    public void CalculateDiscount_WhenSubtotalIsBelowThreshold_ReturnsZero()
    {
        // Arrange
        const decimal subtotal = 999.99m;

        // Act
        var discount = DiscountPolicy.CalculateDiscount(subtotal);

        // Assert — MSTest'te sıra: (beklenen, gerçekleşen)
        Assert.AreEqual(0m, discount);
    }

    [TestMethod]
    public void CalculateDiscount_WhenSubtotalIsExactlyThreshold_AppliesDiscount()
    {
        var discount = DiscountPolicy.CalculateDiscount(_threshold);

        Assert.AreEqual(100m, discount);
    }

    // [DataRow] ≈ xUnit [InlineData]. MSTest'te ayrı bir [Theory] özniteliği yoktur.
    [TestMethod]
    [DataRow(1_000.00, 100.00)]
    [DataRow(2_500.00, 250.00)]
    [DataRow(999.99, 0.00)]
    public void CalculateDiscount_ReturnsExpectedAmount(double subtotal, double expected)
    {
        // Öznitelikler decimal kabul etmez; double alıp decimal'e çeviriyoruz
        // (xUnit ve NUnit'te de aynı kısıt var).
        var discount = DiscountPolicy.CalculateDiscount((decimal)subtotal);

        Assert.AreEqual((decimal)expected, discount);
    }

    [TestMethod]
    public void CalculateDiscount_WhenSubtotalIsNegative_ThrowsArgumentOutOfRange()
    {
        // ThrowsExactly: türetilmiş istisna tiplerini KABUL ETMEZ (xUnit Assert.Throws gibi).
        var exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => DiscountPolicy.CalculateDiscount(-1m));

        Assert.AreEqual("subtotal", exception.ParamName);
    }
}
