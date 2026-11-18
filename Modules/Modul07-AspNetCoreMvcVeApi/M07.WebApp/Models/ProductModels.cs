using System.ComponentModel.DataAnnotations;

namespace M07.WebApp.Models;

/// <summary>Listeleme/detay için görünüm modeli.</summary>
public sealed record ProductViewModel(int Id, string Name, decimal Price, int Stock);

/// <summary>Ürün oluşturma isteği.</summary>
public sealed class CreateProductRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Stock { get; set; }

    /// <summary>Bildirim gönderilecek e-posta (opsiyonel).</summary>
    public string? NotificationEmail { get; set; }
}

/// <summary>Ürün güncelleme isteği.</summary>
public sealed class UpdateProductRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}
