using FluentAssertions;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 1 — REGRESYON KORUMASI, ikinci örnek: ZAYIF DOĞRULAMA
/// Test edilen kod: aynı klasördeki 03-OrderSummaryCalculator.cs
///
/// İlk örnekte (02 numaralı dosya) sorun yanlış GİRDİ seçmekti.
/// Burada sorun yanlış şeyi DOĞRULAMAK:
///
///   • Kod çalışıyor, satır kapsamı %100 görünüyor,
///   • ama test asıl iş kuralına (toplam tutar) hiç bakmıyor.
///
/// Kanıt: OrderSummaryCalculator doğru sürüm, BuggyOrderSummaryCalculator
/// adet çarpımını unutan sürüm. BAD testler ikisinde de yeşil kalıyor.
/// </summary>
public class WeakAssertionTests
{
    private static readonly OrderLine[] Lines =
    [
        new("KLAVYE-01", UnitPrice: 100m, Quantity: 2), // 200 TL
        new("MOUSE-01", UnitPrice: 50m, Quantity: 3),   // 150 TL
    ];

    [Fact]
    public void BAD_AssertsOnlyThatSomethingCameBack()
    {
        // ❌ ZAYIF KORUMA: "null değil" demek "doğru" demek değildir.
        //    Hatalı sürüm de bir sonuç döndürüyor → test yeşil.
        OrderSummaryCalculator.Summarize(Lines).Should().NotBeNull();
        BuggyOrderSummaryCalculator.Summarize(Lines).Should().NotBeNull();
    }

    [Fact]
    public void BAD_AssertsTheEasyFieldAndSkipsTheBusinessRule()
    {
        // ❌ ZAYIF KORUMA: satır sayısı doğrulanıyor, TOPLAM doğrulanmıyor.
        //    Asıl para hesabı bozuk olsa da bu test bunu göremez.
        OrderSummaryCalculator.Summarize(Lines).LineCount.Should().Be(2);
        BuggyOrderSummaryCalculator.Summarize(Lines).LineCount.Should().Be(2);
    }

    [Fact]
    public void BAD_AssertsTotalButInputHidesTheBug()
    {
        // ❌ ZAYIF KORUMA: toplam doğrulanıyor ama her üründen 1 adet var.
        //    Adet 1 iken "fiyat × adet" ile "fiyat" aynı sonucu verir → hata gizlenir.
        var oneOfEach = new OrderLine[]
        {
            new("KLAVYE-01", UnitPrice: 100m, Quantity: 1),
            new("MOUSE-01", UnitPrice: 50m, Quantity: 1),
        };

        OrderSummaryCalculator.Summarize(oneOfEach).Total.Should().Be(150m);
        BuggyOrderSummaryCalculator.Summarize(oneOfEach).Total.Should().Be(150m);
    }

    [Fact]
    public void GOOD_AssertsTheTotal_WithQuantitiesThatMatter()
    {
        // ✅ GÜÇLÜ KORUMA: iş kuralının kendisi (toplam) doğrulanıyor
        //    ve adetler 1'den büyük → çarpım unutulursa sonuç değişir.
        //    Doğru kod: 2×100 + 3×50 = 350. Hatalı kod: 100 + 50 = 150.
        OrderSummaryCalculator.Summarize(Lines).Total.Should().Be(350m);
        BuggyOrderSummaryCalculator.Summarize(Lines).Total
            .Should().Be(150m, "hatalı sürüm adetleri yok sayıyor");
    }
}
