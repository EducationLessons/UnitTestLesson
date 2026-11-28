namespace M11.Layered.Core.Entities;

/// <summary>ANEMİK MODEL — Müşteri. VIP müşteriler indirim alır (kural serviste).</summary>
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsVip { get; set; }
}
