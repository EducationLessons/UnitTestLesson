namespace M11.Layered.Core.Entities;

/// <summary>ANEMİK MODEL — Sipariş satırı.</summary>
public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
