using M12.Clean.Domain.Common;

namespace M12.Clean.Domain.Products;

/// <summary>
/// ZENGİN MODEL — Ürün.
/// Setter'lar private: stok yalnızca DecreaseStock / IncreaseStock ile değişir.
/// "Stok eksiye düşemez" kuralı BURADA; hiçbir servis bunu unutamaz.
/// </summary>
public sealed class Product
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }

    public Product(string name, decimal price, int stock, int id = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Ürün adı zorunludur.");
        if (price <= 0) throw new DomainException("Fiyat sıfırdan büyük olmalıdır.");
        if (stock < 0) throw new DomainException("Stok negatif olamaz.");

        Id = id;
        Name = name;
        Price = price;
        Stock = stock;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Adet sıfırdan büyük olmalıdır.");
        if (Stock < quantity) throw new DomainException($"'{Name}' için yeterli stok yok.");
        Stock -= quantity;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Adet sıfırdan büyük olmalıdır.");
        Stock += quantity;
    }

    // EF Core için
    private Product() => Name = string.Empty;
}
