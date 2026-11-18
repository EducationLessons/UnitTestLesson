namespace M04.TestDoubles.Ports;

/// <summary>Stok deposu sınırı. Gerçekte veritabanı/servis olurdu.</summary>
public interface IInventory
{
    /// <summary>Verilen SKU için mevcut stok adedi.</summary>
    int AvailableQuantity(string sku);

    /// <summary>Stoğu rezerve eder.</summary>
    void Reserve(string sku, int quantity);
}
