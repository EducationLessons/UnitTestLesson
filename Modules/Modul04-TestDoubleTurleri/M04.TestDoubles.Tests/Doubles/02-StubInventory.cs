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
public sealed class StubInventory(IReadOnlyDictionary<string, int> stockLevels) : IInventory
{
    public int AvailableQuantity(string productCode) => stockLevels.GetValueOrDefault(productCode, 0);

    public void Reserve(string productCode, int quantity)
    {
        // Stub, komutları sessizce yutar; durum tutmaz.
    }

    /// <summary>Her ürün için bol stok üreten kısayol.</summary>
    public static StubInventory Unlimited() =>
        new(new UnlimitedStock());

    private sealed class UnlimitedStock : IReadOnlyDictionary<string, int>
    {
        public int this[string key] => int.MaxValue;
        public IEnumerable<string> Keys => [];
        public IEnumerable<int> Values => [];
        public int Count => 0;
        public bool ContainsKey(string key) => true;
        public bool TryGetValue(string key, out int value) { value = int.MaxValue; return true; }
        public IEnumerator<KeyValuePair<string, int>> GetEnumerator() =>
            Enumerable.Empty<KeyValuePair<string, int>>().GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

/// <summary>Deterministik sipariş numarası üreten stub.</summary>
public sealed class StubOrderNumberGenerator(string fixedNumber) : IOrderNumberGenerator
{
    public string Next() => fixedNumber;
}
