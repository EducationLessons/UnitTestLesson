using M04.TestDoubles.Ports;

namespace M04.TestDoubles.Tests.Doubles;

/// <summary>
/// STUB — "hazır cevap veren".
///
/// Stub'ın tek görevi, senaryonun ihtiyaç duyduğu GİRDİYİ üretmektir.
/// Burada "her ürün için sonsuz stok var" ya da "hiç stok yok" gibi
/// senaryoları tek satırda kurabiliyoruz.
///
/// KURAL: bir stub üzerinde çağrı doğrulaması YAPMAYIN.
/// "AvailableQuantity 3 kez çağrıldı mı?" sorusu, uygulama detayına bağlanmaktır.
/// </summary>
public sealed class StubInventory(IReadOnlyDictionary<string, int>? stockLevels = null) : IInventory
{
    // Sözlük verilmediyse (null) her ürün için sınırsız stok var demektir.
    public int AvailableQuantity(string productCode) =>
        stockLevels is null ? int.MaxValue : stockLevels.GetValueOrDefault(productCode, 0);

    public void Reserve(string productCode, int quantity)
    {
        // Stub, komutları sessizce yutar; durum tutmaz.
    }

    /// <summary>Her ürün için bol stok üreten kısayol.</summary>
    public static StubInventory Unlimited() => new();
}

/// <summary>Deterministik sipariş numarası üreten stub.</summary>
public sealed class StubOrderNumberGenerator(string fixedNumber) : IOrderNumberGenerator
{
    public string Next() => fixedNumber;
}
