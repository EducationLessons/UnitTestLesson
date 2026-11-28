using M12.Clean.Domain.Common;

namespace M12.Clean.Domain.Customers;

/// <summary>ZENGİN MODEL — Müşteri.</summary>
public sealed class Customer
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Email { get; private set; }
    public bool IsVip { get; private set; }

    public Customer(string name, string email, bool isVip, int id = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Müşteri adı zorunludur.");
        if (string.IsNullOrWhiteSpace(email)) throw new DomainException("E-posta zorunludur.");

        Id = id;
        Name = name;
        Email = email;
        IsVip = isVip;
    }

    // EF Core için
    private Customer() => Name = Email = string.Empty;
}
