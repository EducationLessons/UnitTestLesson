namespace M08.LayeredDdd.Application.Cqrs;

// ============================================================================
// KONU 05 — "CQRS/MediatR handler'larını kullanım senaryosu olarak test et"
//
// MediatR ve benzeri kütüphaneler AYNI deseni uygular: komut → pipeline → handler.
// MediatR 13+ ticari lisanslı olduğu için burada bu deseni BAĞIMLILIKSIZ,
// elle ve küçük yazıyoruz. Kavramlar birebir eşleşir:
//
//   Bu repo                               MediatR
//   ------------------------------------  ---------------------------
//   ICommand<TResult>                     IRequest<TResponse>
//   ICommandHandler<TCommand, TResult>    IRequestHandler<,>
//   ICommandPipelineBehavior<,>           IPipelineBehavior<,>
//   ICommandDispatcher.SendAsync          IMediator.Send
//
// Böylece öğrenciler "sihirli" bir kütüphaneyi değil, MEKANİZMAYI görür.
// ============================================================================

/// <summary>Sonuç döndüren bir komut (CQRS: Command).</summary>
public interface ICommand<TResult>;

/// <summary>Bir komutu işleyen kullanım senaryosu.</summary>
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

/// <summary>
/// Handler'ın ETRAFINA sarılan ortak davranış (doğrulama, loglama, transaction...).
/// <paramref name="next"/> çağrılmazsa zincir — ve handler — hiç çalışmaz.
/// </summary>
public interface ICommandPipelineBehavior<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, Func<Task<TResult>> next, CancellationToken cancellationToken = default);
}

/// <summary>Komutu doğru handler'a, pipeline'dan geçirerek ulaştırır.</summary>
public interface ICommandDispatcher
{
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default);
}
