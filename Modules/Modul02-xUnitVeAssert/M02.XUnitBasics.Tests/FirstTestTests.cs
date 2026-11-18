using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 02 — "İlk test Arrange–Act–Assert kullanır"
///
/// AAA, testin üç sorusunu görsel olarak ayırır:
///   Arrange : Senaryo hangi durumda başlıyor?
///   Act     : Sistem üzerinde hangi TEK eylemi çalıştırıyoruz?
///   Assert  : Gözlemlenebilir sonuç ne olmalı?
///
/// Kural: bir testte tek bir "Act" olur. İki eylem varsa muhtemelen iki test vardır.
/// </summary>
public class FirstTestTests
{
    [Fact]
    public void Reserve_WithAvailableStock_DecreasesStock()
    {
        // Arrange — minimum durum
        var product = new Product("KLAVYE-01", "Mekanik Klavye", 750m, stock: 10);

        // Act — tek eylem
        product.Reserve(3);

        // Assert — gözlemlenebilir sonuç
        Assert.Equal(7, product.Stock);
    }
}
