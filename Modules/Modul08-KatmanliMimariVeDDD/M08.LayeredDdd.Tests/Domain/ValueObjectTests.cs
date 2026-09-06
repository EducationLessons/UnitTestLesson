using FluentAssertions;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Tests.Domain;

/// <summary>
/// KONU 07 — "Değer nesnesi, varlık ve aggregate FARKLI şekilde test edilir"
///
/// DEĞER NESNESİ testinin odağı:
///   1. YAPISAL EŞİTLİK (kimlik yok),
///   2. DOĞRULAMA (geçersiz nesne HİÇ oluşamaz),
///   3. DEĞİŞMEZLİK (işlemler yeni nesne döndürür).
/// </summary>
public class ValueObjectTests
{
    [Fact]
    public void TwoMoniesWithSameValues_AreEqual()
    {
        // Yapısal eşitlik: aynı alanlar → aynı nesne sayılır.
        var first = new Money(100.00m, "TRY");
        var second = new Money(100.00m, "TRY");

        first.Should().Be(second);
        (first == second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void MoniesWithDifferentCurrency_AreNotEqual()
    {
        new Money(100m, "TRY").Should().NotBe(new Money(100m, "USD"));
    }

    [Fact]
    public void Currency_IsNormalisedToUpperCase()
    {
        // Normalizasyon da bir davranıştır: "try" ve "TRY" aynı nesneyi üretmeli.
        new Money(10m, "try").Should().Be(new Money(10m, "TRY"));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-1000)]
    public void Construction_WithNegativeAmount_Throws(decimal amount)
    {
        // GEÇERSİZ DURUM HİÇ OLUŞMAMALI: doğrulama kurucuda yapılır.
        var act = () => new Money(amount, "TRY");

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("T")]
    [InlineData("TRYY")]
    public void Construction_WithInvalidCurrency_Throws(string currency)
    {
        var act = () => new Money(10m, currency);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Add_ReturnsNewInstance_AndLeavesOriginalUnchanged()
    {
        // DEĞİŞMEZLİK: orijinal nesne asla değişmez.
        var original = Money.Try(100m);

        var sum = original.Add(Money.Try(50m));

        sum.Amount.Should().Be(150m);
        original.Amount.Should().Be(100m, "değer nesneleri değiştirilemez olmalıdır");
    }

    [Fact]
    public void Add_WithDifferentCurrency_Throws()
    {
        var act = () => Money.Try(100m).Add(new Money(50m, "USD"));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TRY / USD*");
    }

    [Fact]
    public void Amount_IsRoundedToTwoDecimals()
    {
        new Money(10.005m, "TRY").Amount.Should().Be(10.01m);
    }
}
