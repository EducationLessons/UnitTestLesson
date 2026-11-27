namespace M04.TestDoubles.Ports;

/// <summary>Stok deposu sınırı. Gerçekte veritabanı/servis olurdu.</summary>
public interface IInventory
{
    /// <summary>Verilen ürün kodu için mevcut stok adedi.</summary>
    int AvailableQuantity(string productCode);

    /// <summary>Stoğu rezerve eder.</summary>
    void Reserve(string productCode, int quantity);
}
