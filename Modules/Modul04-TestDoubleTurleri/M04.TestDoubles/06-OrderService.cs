using M04.TestDoubles.Ports;

namespace M04.TestDoubles;

/// <summary>
/// Sipariş oluşturma kullanım senaryosu (use case).
///
/// Dört farklı işbirlikçisi (collaborator) var. Modül 04'ün amacı,
/// her biri için EN HAFİF test double'ı seçmeyi öğretmektir:
///
///   IAuditLog             → çoğu testte kullanılmaz          → Dummy
///   IInventory            → senaryoya girdi sağlar            → Stub / Fake
///   IOrderNumberGenerator → kontrollü, deterministik çıktı    → Stub
///   IEmailSender          → gözlemlenemeyen dış etki          → Mock / Spy
/// </summary>
public sealed class OrderService(
    IInventory inventory,
    IOrderNumberGenerator orderNumberGenerator,
    IEmailSender emailSender,
    IAuditLog auditLog)
{
    public OrderResult Place(string customerEmail, IReadOnlyList<OrderLine> lines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerEmail);
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count == 0)
        {
            return OrderResult.Failure("Sipariş en az bir satır içermelidir.");
        }

        // 1) Stok kontrolü — IInventory'den GİRDİ alıyoruz (sorgu).
        foreach (var line in lines)
        {
            if (inventory.AvailableQuantity(line.ProductCode) < line.Quantity)
            {
                auditLog.Write($"Stok yetersiz: {line.ProductCode}");
                return OrderResult.Failure($"'{line.ProductCode}' için yeterli stok yok.");
            }
        }

        // 2) Rezervasyon — IInventory üzerinde DURUM değiştiriyoruz (komut).
        foreach (var line in lines)
        {
            inventory.Reserve(line.ProductCode, line.Quantity);
        }

        var orderNumber = orderNumberGenerator.Next();

        // 3) Bildirim — gözlemlenemeyen dış etki. Doğrulaması ancak MOCK ile yapılır.
        emailSender.SendOrderConfirmation(customerEmail, orderNumber);

        auditLog.Write($"Sipariş oluşturuldu: {orderNumber}");

        return OrderResult.Success(orderNumber);
    }

    /// <summary>Sipariş toplamı — saf hesap, hiçbir işbirlikçi kullanmaz.</summary>
    public static decimal Total(IReadOnlyList<OrderLine> lines) =>
        lines.Sum(l => l.Quantity * l.UnitPrice);
}
