namespace M07.WebApp.Domain;

/// <summary>Ürün varlığı.</summary>
public sealed class Product(int id, string name, decimal price, int stock)
{
    public int Id { get; } = id;
    public string Name { get; private set; } = name;
    public decimal Price { get; private set; } = price;
    public int Stock { get; private set; } = stock;

    public void Update(string name, decimal price, int stock)
    {
        Name = name;
        Price = price;
        Stock = stock;
    }
}
