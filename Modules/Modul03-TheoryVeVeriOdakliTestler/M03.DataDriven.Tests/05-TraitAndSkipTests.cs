using M03.DataDriven;

namespace M03.DataDriven.Tests;

/// <summary>
/// KONU 05 — "Kategorilendirme ve çalıştırmayı kontrol etme"
///
/// [Trait] testleri etiketler; CI'da filtrelemek için kullanılır:
///   dotnet test --filter "Kategori=Hizli"
///   dotnet test --filter "Kategori!=Yavas"
///
/// Skip ise testi GEÇİCİ olarak devre dışı bırakır.
/// KURAL: her Skip'in bir SAHİBİ ve bir ÇIKIŞ KOŞULU olmalıdır.
/// "Neden atlandı" ve "ne zaman geri açılacak" yazılmayan Skip, ölü koddur.
/// </summary>
[Trait("Kategori", "Hizli")]
public class TraitAndSkipTests
{
    [Fact]
    [Trait("Konu", "Kargo")]
    public void Calculate_IsFastAndDeterministic()
    {
        Assert.Equal(30m, ShippingCalculator.Calculate(100m, 1, ShippingZone.Local));
    }

    [Fact(Skip = "ISSUE-482: Yurt dışı tarifesi 2026 Q2'de değişecek. Sahip: @kargo-ekibi")]
    public void Calculate_International_UsesNewTariff()
    {
        // Bu test kasıtlı olarak atlanıyor ve bunu RAPORDA görüyoruz.
        Assert.Equal(999m, ShippingCalculator.Calculate(100m, 1, ShippingZone.International));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(0.0)]
    public void Calculate_WithNonPositiveWeight_Throws(double weightKg)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ShippingCalculator.Calculate(100m, weightKg, ShippingZone.Local));
    }
}
