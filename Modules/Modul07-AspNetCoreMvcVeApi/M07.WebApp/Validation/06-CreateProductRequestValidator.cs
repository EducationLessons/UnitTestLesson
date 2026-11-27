using FluentValidation;
using M07.WebApp.Domain;
using M07.WebApp.Models;

namespace M07.WebApp.Validation;

/// <summary>
/// KONU 05 — "FluentValidation doğrulayıcılarını DOĞRUDAN test edin"
///
/// Doğrulama kuralları, controller akışından BAĞIMSIZ olarak test edilmelidir.
/// Böylece hem test sayısı hem de test hızı controller'a yüklenmez.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ürün adı zorunludur.")
            .MinimumLength(3).WithMessage("Ürün adı en az 3 karakter olmalıdır.")
            .MaximumLength(100).WithMessage("Ürün adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Fiyat pozitif olmalıdır.")
            .LessThanOrEqualTo(PricingRules.MaxPrice)
                .WithMessage($"Fiyat {PricingRules.MaxPrice:0} üzerinde olamaz.");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("Stok negatif olamaz.");

        // Koşullu kural: e-posta yalnızca DOLDURULMUŞSA doğrulanır.
        RuleFor(x => x.NotificationEmail)
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
            .When(x => !string.IsNullOrWhiteSpace(x.NotificationEmail));
    }
}
