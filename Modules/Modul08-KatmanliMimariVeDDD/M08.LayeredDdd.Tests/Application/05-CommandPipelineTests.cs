using FluentAssertions;
using M08.LayeredDdd.Application.Cqrs;
using M08.LayeredDdd.Application.UseCases;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Tests.Application;

/// <summary>
/// KONU 05 — "CQRS/MediatR handler'larını kullanım senaryosu olarak test et" (UNIT kısmı)
///
/// Pipeline parçalarını tek tek, DI konteyneri OLMADAN test ediyoruz:
///   • doğrulayıcı → saf fonksiyon gibi,
///   • behavior    → sahte bir "next" delegesiyle: çağrıldı mı, çağrılmadı mı?
///
/// Handler'ın kendisi zaten PlaceOrderHandlerTests'te doğrudan new'leniyor.
/// Kayıt ve sıra ise CommandPipelineIntegrationTests'in konusudur.
/// </summary>
public class CommandPipelineTests
{
    private static PlaceOrderCommand Command(params PlaceOrderLine[] lines) =>
        new(OrderId.New(), CustomerId.New(), lines);

    [Fact]
    public void Validator_WithWellFormedLines_ReturnsNoErrors()
    {
        var sut = new PlaceOrderCommandValidator();

        var errors = sut.Validate(Command(new PlaceOrderLine("KLAVYE-01", 2, 750m)));

        errors.Should().BeEmpty();
    }

    [Fact]
    public void Validator_ReportsEveryProblemWithItsLineNumber()
    {
        var sut = new PlaceOrderCommandValidator();

        var errors = sut.Validate(Command(
            new PlaceOrderLine("KLAVYE-01", 1, 750m),
            new PlaceOrderLine(" ", 0, -5m)));

        // Kullanıcıya TÜM hataları birden söylemek, tek tek düzelttirmekten iyidir.
        errors.Should().BeEquivalentTo(
            "Satır 2: Ürün kodu zorunludur.",
            "Satır 2: adet pozitif olmalıdır.",
            "Satır 2: birim fiyat pozitif olmalıdır.");
    }

    [Fact]
    public async Task ValidationBehavior_WhenCommandIsValid_CallsNextAndReturnsItsResult()
    {
        // Arrange — "next" sahte: handler yerine sabit bir sonuç döner.
        var sut = new ValidationBehavior<PlaceOrderCommand, PlaceOrderResult>([new PlaceOrderCommandValidator()]);
        var expected = PlaceOrderResult.Failure("handler'dan geldi");
        var nextCalls = 0;

        // Act
        var result = await sut.HandleAsync(
            Command(new PlaceOrderLine("KLAVYE-01", 1, 750m)),
            () => { nextCalls++; return Task.FromResult(expected); });

        // Assert — behavior sonucu DEĞİŞTİRMEDEN geçirmeli.
        nextCalls.Should().Be(1);
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task ValidationBehavior_WhenCommandIsInvalid_ThrowsAndShortCircuits()
    {
        var sut = new ValidationBehavior<PlaceOrderCommand, PlaceOrderResult>([new PlaceOrderCommandValidator()]);
        var nextCalls = 0;

        var act = () => sut.HandleAsync(
            Command(new PlaceOrderLine("KLAVYE-01", 0, 750m)),
            () => { nextCalls++; return Task.FromResult(PlaceOrderResult.Failure("çalışmamalıydı")); });

        var exception = await act.Should().ThrowAsync<CommandValidationException>();
        exception.Which.Errors.Should().ContainSingle()
            .Which.Should().Be("Satır 1: adet pozitif olmalıdır.");

        // KISA DEVRE: handler'a hiç ulaşılmadı.
        nextCalls.Should().Be(0);
    }

    [Fact]
    public async Task ValidationBehavior_WithoutValidators_IsTransparent()
    {
        // Doğrulayıcısı olmayan komutlar da aynı açık generik behavior'dan geçer.
        var sut = new ValidationBehavior<PlaceOrderCommand, PlaceOrderResult>([]);
        var expected = PlaceOrderResult.Failure("geçti");

        var result = await sut.HandleAsync(Command(), () => Task.FromResult(expected));

        result.Should().BeSameAs(expected);
    }
}
