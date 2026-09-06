using FluentAssertions;
using M07.WebApp.Domain;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 10 — TDD döngüsü: Red → Green → Refactor
///
/// Aşağıdaki testler, <see cref="StockBadge"/> geliştirilirken YAZILDIKLARI SIRAYLA duruyor.
/// Eğitimde bunları tek tek silip yeniden yazdırarak döngüyü canlı gösterebilirsiniz.
///
/// Döngünün kuralları:
///   • RED     : Her seferinde TEK bir eksik davranışı ifade et. Test KIRIK olmalı.
///   • GREEN   : Testi geçiren EN KÜÇÜK değişikliği yap. Güzel olmasına gerek yok.
///   • REFACTOR: Testler yeşilken tasarımı iyileştir. Yeni davranış EKLEME.
/// </summary>
public class TddWalkthroughTests
{
    // --- 1. döngü ---------------------------------------------------------
    [Fact]
    public void For_WhenOutOfStock_ShowsSoldOut()
    {
        StockBadge.For(0).Should().Be("Tükendi");
    }

    // --- 2. döngü ---------------------------------------------------------
    [Theory]
    [InlineData(1, "Son 1 ürün")]
    [InlineData(4, "Son 4 ürün")]
    public void For_WhenStockIsLow_ShowsUrgencyMessage(int stock, string expected)
    {
        StockBadge.For(stock).Should().Be(expected);
    }

    // --- 3. döngü ---------------------------------------------------------
    [Theory]
    [InlineData(5)]   // SINIR: eşik dahil → artık "aciliyet" yok
    [InlineData(50)]
    public void For_WhenStockIsHealthy_ShowsInStock(int stock)
    {
        StockBadge.For(stock).Should().Be("Stokta");
    }

    // --- 4. döngü: hata yolu ---------------------------------------------
    [Fact]
    public void For_WithNegativeStock_Throws()
    {
        var act = () => StockBadge.For(-1);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
