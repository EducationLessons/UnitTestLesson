namespace M08.LayeredDdd.Application.Cqrs;

/// <summary>
/// Bir komutun BİÇİMSEL kurallarını kontrol eden doğrulayıcı.
/// Handler'dan ÖNCE, pipeline'da çalışır.
/// </summary>
public interface ICommandValidator<in TCommand>
{
    IReadOnlyList<string> Validate(TCommand command);
}

/// <summary>Pipeline doğrulaması başarısız olduğunda fırlatılır.</summary>
public sealed class CommandValidationException(IReadOnlyList<string> errors)
    : Exception("Komut doğrulaması başarısız: " + string.Join(" | ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

/// <summary>
/// Pipeline behavior örneği: doğrulama.
///
/// Behavior handler'ın İÇİNDE değil, DIŞINDA yaşar. Bu yüzden test stratejisi ikiye ayrılır:
///   • Handler  → doğrudan new'lenir; behavior'dan habersizdir.
///   • Behavior → (a) doğrudan new'lenip sahte bir "next" ile test edilir,
///                (b) ServiceCollection ile KAYDIN ve SIRANIN doğru olduğu entegrasyon testiyle doğrulanır.
///
/// Kural: doğrulama başarısızsa handler HİÇ çalışmamalıdır.
/// </summary>
public sealed class ValidationBehavior<TCommand, TResult>(IEnumerable<ICommandValidator<TCommand>> validators)
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public Task<TResult> HandleAsync(
        TCommand command, Func<Task<TResult>> next, CancellationToken cancellationToken = default)
    {
        var errors = validators
            .SelectMany(validator => validator.Validate(command))
            .ToList();

        if (errors.Count > 0)
        {
            // next() ÇAĞRILMAZ → handler'a hiç ulaşılmaz (kısa devre).
            throw new CommandValidationException(errors);
        }

        return next();
    }
}
