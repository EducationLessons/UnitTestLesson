namespace M11.Layered.Core.Entities;

/// <summary>
/// ANEMİK MODEL — Sipariş.
/// Toplamlar, durum ve satırlar dışarıdan atanır. Tutarlılığı (Total = Subtotal - Discount + Shipping)
/// garanti eden hiçbir şey yok; bunu doğru hesaplamak OrderService'in sorumluluğunda.
/// </summary>
public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}
