using FluentValidation.TestHelper;
using M07.WebApp.Models;
using M07.WebApp.Validation;

namespace M07.WebApp.Tests;

/// <summary>
/// KONU 05 — "FluentValidation doğrulayıcılarını DOĞRUDAN test edin"
///
/// TestValidate / TestValidateAsync, doğrulayıcıyı controller olmadan çalıştırır ve
/// ShouldHaveValidationErrorFor / ShouldNotHaveValidationErrorFor ile
/// HANGİ ÖZELLİK için hata üretildiğini okunaklı biçimde doğrular.
///
/// Bu testler controller testlerinden AYRI durur:
///   • doğrulama kuralları burada,
///   • controller'ın "geçersiz modelde ne yaptığı" orada.
/// </summary>
public class ValidatorTests
{
    private readonly CreateProductRequestValidator _validator = new();

    private static CreateProductRequest ValidRequest() => new()
    {
        Name = "Mekanik Klavye",
        Price = 750m,
        Stock = 10,
    };

    [Fact]
    public void Validate_WithValidRequest_HasNoErrors()
    {
        var result = _validator.TestValidate(ValidRequest());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")] // minimum 3 karakter
    public void Validate_WithTooShortName_HasErrorForName(string name)
    {
        var request = ValidRequest();
        request.Name = name;

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Validate_WithNameAtMinimumLength_IsAccepted()
    {
        // SINIR: tam 3 karakter kabul edilmeli.
        var request = ValidRequest();
        request.Name = "Kdo";

        _validator.TestValidate(request).ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WithNonPositivePrice_HasErrorForPrice(decimal price)
    {
        var request = ValidRequest();
        request.Price = price;

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.Price)
            .WithErrorMessage("Fiyat pozitif olmalıdır.");
    }

    [Fact]
    public void Validate_WithNegativeStock_HasErrorForStock()
    {
        var request = ValidRequest();
        request.Stock = -1;

        _validator.TestValidate(request).ShouldHaveValidationErrorFor(x => x.Stock);
    }

    [Fact]
    public void Validate_WithInvalidEmail_HasErrorForNotificationEmail()
    {
        var request = ValidRequest();
        request.NotificationEmail = "gecersiz-eposta";

        _validator.TestValidate(request).ShouldHaveValidationErrorFor(x => x.NotificationEmail);
    }

    [Fact]
    public void Validate_WithEmptyEmail_SkipsEmailRule()
    {
        // KOŞULLU kural (When): boş bırakılırsa e-posta kuralı hiç çalışmaz.
        var request = ValidRequest();
        request.NotificationEmail = null;

        _validator.TestValidate(request).ShouldNotHaveValidationErrorFor(x => x.NotificationEmail);
    }

    [Fact]
    public async Task ValidateAsync_WorksTheSameWay()
    {
        var request = ValidRequest();
        request.Price = -5m;

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Price);
    }
}
