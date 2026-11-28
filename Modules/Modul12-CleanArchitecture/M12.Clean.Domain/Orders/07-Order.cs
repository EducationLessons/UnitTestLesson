using M12.Clean.Domain.Common;
using M12.Clean.Domain.Customers;
using M12.Clean.Domain.Products;

namespace M12.Clean.Domain.Orders;

/// <summary>
/// ZENGİN MODEL — Sipariş (aggregate root).
///
/// Katmanlı mimarideki OrderService'te duran kuralların hepsi burada:
///   K1. En az bir satır; adet 1–10            → Place + OrderLine
///   K2. Stok kontrolü ve düşümü               → Place + Product.DecreaseStock
///   K3–K4. İndirim ve kargo                   → PricingPolicy
///   K5. 24 saat içinde ve Pending iken iptal  → Cancel
///
/// "Şimdi" dışarıdan parametre olarak gelir (DateTimeOffset now). Domain saati OKUMAZ,
/// bu yüzden testte istediğimiz ana (tam 24. saat dahil) gidebiliriz.
/// Durum ve toplamlar private set: nesne hiçbir zaman tutarsız bir hâle sokulamaz.
/// </summary>
public sealed class Order
{
    public static readonly TimeSpan CancellationWindow = TimeSpan.FromHours(24);

    private readonly List<OrderLine> _lines = [];

    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal ShippingFee { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines;

    public static Order Place(
        Customer customer,
        IReadOnlyCollection<(Product Product, int Quantity)> items,
        DateTimeOffset now)
    {
        if (items.Count == 0)
            throw new DomainException("Sipariş en az bir satır içermelidir.");

        var order = new Order
        {
            CustomerId = customer.Id,
            CreatedAt = now,
            Status = OrderStatus.Pending,
        };

        // Önce tüm satırları oluştur (adet kuralı), sonra stoğu düş.
        foreach (var (product, quantity) in items)
            order._lines.Add(new OrderLine(product.Id, quantity, product.Price));

        foreach (var (product, quantity) in items)
            product.DecreaseStock(quantity);

        var totals = PricingPolicy.Calculate(order._lines.Sum(l => l.LineTotal), customer.IsVip);
        order.Subtotal = totals.Subtotal;
        order.Discount = totals.Discount;
        order.ShippingFee = totals.ShippingFee;
        order.Total = totals.Total;

        return order;
    }

    public void Cancel(DateTimeOffset now, IReadOnlyCollection<Product> products)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Yalnızca bekleyen siparişler iptal edilebilir.");

        if (now - CreatedAt > CancellationWindow)
            throw new DomainException("Sipariş 24 saati geçtiği için iptal edilemez.");

        foreach (var line in _lines)
        {
            var product = products.SingleOrDefault(p => p.Id == line.ProductId)
                          ?? throw new DomainException($"Ürün bulunamadı: {line.ProductId}");
            product.IncreaseStock(line.Quantity);
        }

        Status = OrderStatus.Cancelled;
    }

    // EF Core için
    private Order() { }
}
