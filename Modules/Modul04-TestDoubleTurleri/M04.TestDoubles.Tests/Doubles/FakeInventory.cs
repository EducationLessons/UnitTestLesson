using M04.TestDoubles.Ports;

namespace M04.TestDoubles.Tests.Doubles;

/// <summary>
/// FAKE — "çalışan ama basitleştirilmiş uygulama".
///
/// Stub'dan farkı: GERÇEK BİR DAVRANIŞI vardır. Rezervasyon yapınca stok
/// gerçekten azalır. Bu sayede "iki kez sipariş verilirse ikincisi reddedilir"
/// gibi DURUM tabanlı senaryoları test edebiliriz.
///
/// Tipik örnek: bellek içi repository. Testler hızlı kalır ama
/// senaryo gerçek bir depo gibi davranır.
/// </summary>
public sealed class FakeInventory : IInventory
{
    private readonly Dictionary<string, int> _stock;

    public FakeInventory(IDictionary<string, int>? initialStock = null)
    {
        _stock = initialStock is null ? [] : new Dictionary<string, int>(initialStock);
    }

    public int AvailableQuantity(string sku) => _stock.GetValueOrDefault(sku, 0);

    public void Reserve(string sku, int quantity)
    {
        var available = AvailableQuantity(sku);
        if (quantity > available)
        {
            // Gerçek depo gibi davranıyoruz: geçersiz durumu sessizce kabul etmiyoruz.
            throw new InvalidOperationException($"'{sku}' için yeterli stok yok.");
        }

        _stock[sku] = available - quantity;
    }
}
