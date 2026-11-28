namespace M06.BestPractices.Tests.DortNitelik;

/// <summary>
/// NİTELİK 2 — REFACTORING DAYANIKLILIĞI için test edilecek kod. Testi: aynı klasördeki 02 numaralı dosya.
///
/// Sepetin GÖZLEMLENEBİLİR DAVRANIŞI bu arayüzdür.
/// Aşağıdaki iki sınıf aynı davranışı farklı iç yapıyla sunar.
/// </summary>
public interface IBasket
{
    void Add(string productCode, int quantity);
    int QuantityOf(string productCode);
    int DistinctItemCount { get; }
}

/// <summary>Refactoring ÖNCESİ: iç temsil bir liste.</summary>
public sealed class ListBasket : IBasket
{
    private readonly List<(string ProductCode, int Quantity)> _items = [];

    public void Add(string productCode, int quantity)
    {
        var index = _items.FindIndex(x => x.ProductCode == productCode);
        if (index >= 0)
        {
            _items[index] = (productCode, _items[index].Quantity + quantity);
            return;
        }

        _items.Add((productCode, quantity));
    }

    public int QuantityOf(string productCode) =>
        _items.Where(x => x.ProductCode == productCode).Sum(x => x.Quantity);

    public int DistinctItemCount => _items.Count;
}

/// <summary>Refactoring SONRASI: aynı davranış, farklı iç temsil (sözlük).</summary>
public sealed class DictionaryBasket : IBasket
{
    private readonly Dictionary<string, int> _quantities = [];

    public void Add(string productCode, int quantity) =>
        _quantities[productCode] = QuantityOf(productCode) + quantity;

    public int QuantityOf(string productCode) => _quantities.GetValueOrDefault(productCode);

    public int DistinctItemCount => _quantities.Count;
}
