namespace M09.IntegrationApi.Domain;

/// <summary>
/// Bir kitabın belirli bir süre için ayrılması.
/// Süresi dolan ayırmalar arka plan servisi tarafından temizlenir (KONU 08).
/// </summary>
public sealed class BookReservation
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>Bu ana gelindiğinde (dahil) ayırma geçersizdir.</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }
}
