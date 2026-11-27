using M08.LayeredDdd.Application.Cqrs;

namespace M08.LayeredDdd.Application.UseCases;

/// <summary>
/// Komutun BİÇİMSEL doğrulaması (boş ürün kodu, sıfır adet, negatif fiyat...).
/// İş kuralları (limit, durum geçişleri) burada DEĞİL, aggregate'in içindedir.
/// </summary>
public sealed class PlaceOrderCommandValidator : ICommandValidator<PlaceOrderCommand>
{
    public IReadOnlyList<string> Validate(PlaceOrderCommand request)
    {
        var errors = new List<string>();

        for (var i = 0; i < request.Lines.Count; i++)
        {
            var line = request.Lines[i];

            if (string.IsNullOrWhiteSpace(line.ProductCode))
            {
                errors.Add($"Satır {i + 1}: Ürün kodu zorunludur.");
            }

            if (line.Quantity <= 0)
            {
                errors.Add($"Satır {i + 1}: adet pozitif olmalıdır.");
            }

            if (line.UnitPrice <= 0)
            {
                errors.Add($"Satır {i + 1}: birim fiyat pozitif olmalıdır.");
            }
        }

        return errors;
    }
}
