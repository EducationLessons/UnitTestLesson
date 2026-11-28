using System.Collections;
using System.Reflection;
using FluentAssertions;

namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 2 — REFACTORING DAYANIKLILIĞI (Refactoring resistance)
/// Test edilen kod: aynı klasördeki 01-Baskets.cs
///
/// Soru: "Davranış AYNI kalıp iç yapı değişirse bu test YANLIŞ ALARM verir mi?"
///
/// Yanlış alarm (false positive) = kod doğru çalışıyor ama test kırmızı.
/// Sebebi hep aynıdır: test DAVRANIŞA değil, İÇ YAPIYA bağlanmıştır.
/// Yanlış alarmlar çoğaldıkça ekip kırmızı testi ciddiye almayı bırakır.
///
/// Kanıt için aynı sepetin iki sürümü var:
///   • ListBasket       → refactoring ÖNCESİ (List tutar)
///   • DictionaryBasket → refactoring SONRASI (Dictionary tutar)
/// İkisinin DAVRANIŞI birebir aynıdır.
/// </summary>
public class RefactoringResistanceTests
{
    [Fact]
    public void BAD_TestCoupledToPrivateField_PassesBeforeRefactoring()
    {
        var basket = new ListBasket();
        basket.Add("KLAVYE-01", 1);
        basket.Add("KLAVYE-01", 2);
        basket.Add("MOUSE-01", 1);

        // ❌ KIRILGAN: reflection ile _items adlı private alanı okuyoruz.
        //    Alanın ADI ve TİPİ artık testin bir parçası.
        var field = typeof(ListBasket).GetField("_items", BindingFlags.NonPublic | BindingFlags.Instance);
        var items = (ICollection)field!.GetValue(basket)!;

        // Bugün geçiyor — ama yalnızca iç yapı değişmediği sürece.
        items.Count.Should().Be(2);
    }

    [Fact]
    public void BAD_SameTest_RaisesFalseAlarmAfterRefactoring()
    {
        // Aynı senaryo, refactoring SONRASI sürümle.
        var basket = new DictionaryBasket();
        basket.Add("KLAVYE-01", 1);
        basket.Add("KLAVYE-01", 2);
        basket.Add("MOUSE-01", 1);

        // Sepet hâlâ DOĞRU çalışıyor:
        basket.DistinctItemCount.Should().Be(2);

        // ❌ YANLIŞ ALARM: _items alanı artık yok (adı _quantities oldu).
        //    Yukarıdaki kırılgan test bu sürümde NullReferenceException ile patlar.
        //    Hata yok, ama test kırmızı.
        var field = typeof(DictionaryBasket).GetField("_items", BindingFlags.NonPublic | BindingFlags.Instance);
        field.Should().BeNull();

        var brittleTest = () => (ICollection)field!.GetValue(basket)!;
        brittleTest.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void GOOD_BehaviourTest_PassesBeforeRefactoring()
    {
        var basket = new ListBasket();

        basket.Add("KLAVYE-01", 1);
        basket.Add("KLAVYE-01", 2);
        basket.Add("MOUSE-01", 1);

        // ✅ DAYANIKLI: yalnızca genel API (gözlemlenebilir davranış).
        //    İçeride List mi Dictionary mi olduğu bizi ilgilendirmez.
        basket.QuantityOf("KLAVYE-01").Should().Be(3);
        basket.QuantityOf("MOUSE-01").Should().Be(1);
        basket.DistinctItemCount.Should().Be(2);
    }

    [Fact]
    public void GOOD_SameBehaviourTest_StillPassesAfterRefactoring()
    {
        // ✅ Üstteki testle TEK fark bu satır: hangi sürümün kullanıldığı.
        var basket = new DictionaryBasket();

        basket.Add("KLAVYE-01", 1);
        basket.Add("KLAVYE-01", 2);
        basket.Add("MOUSE-01", 1);

        // Doğrulamalara DOKUNULMADI ve hepsi hâlâ geçiyor.
        basket.QuantityOf("KLAVYE-01").Should().Be(3);
        basket.QuantityOf("MOUSE-01").Should().Be(1);
        basket.DistinctItemCount.Should().Be(2);
    }
}
