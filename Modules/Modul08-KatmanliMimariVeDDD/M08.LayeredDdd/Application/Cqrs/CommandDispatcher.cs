namespace M08.LayeredDdd.Application.Cqrs;

/// <summary>
/// Handler'ı ve behavior'ları DI konteynerinden çözen basit dispatcher.
///
/// Sıra kuralı: İLK kaydedilen behavior EN DIŞTADIR.
///   behavior[0] → behavior[1] → ... → handler
///
/// Bu sınıfın kendisi unit test edilmez; doğruluğu, gerçek bir ServiceCollection
/// ile kurulan ENTEGRASYON testiyle (kayıt + sıra + kısa devre) kanıtlanır.
/// </summary>
public sealed class CommandDispatcher(IServiceProvider serviceProvider) : ICommandDispatcher
{
    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Derleme zamanında yalnızca ICommand<TResult> biliniyor; gerçek komut tipini
        // çalışma zamanında kapatıyoruz (MediatR da aynı yöntemi kullanır).
        var pipelineType = typeof(Pipeline<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var pipeline = (IPipeline<TResult>)Activator.CreateInstance(pipelineType)!;

        return pipeline.RunAsync(command, serviceProvider, cancellationToken);
    }

    private interface IPipeline<TResult>
    {
        Task<TResult> RunAsync(ICommand<TResult> command, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class Pipeline<TCommand, TResult> : IPipeline<TResult>
        where TCommand : ICommand<TResult>
    {
        public Task<TResult> RunAsync(ICommand<TResult> command, IServiceProvider services, CancellationToken cancellationToken)
        {
            var typedCommand = (TCommand)command;

            var handler = services.GetService(typeof(ICommandHandler<TCommand, TResult>)) as ICommandHandler<TCommand, TResult>
                ?? throw new InvalidOperationException(
                    $"'{typeof(TCommand).Name}' için kayıtlı bir handler bulunamadı.");

            var behaviors =
                services.GetService(typeof(IEnumerable<ICommandPipelineBehavior<TCommand, TResult>>))
                    as IEnumerable<ICommandPipelineBehavior<TCommand, TResult>>
                ?? [];

            // Zinciri İÇTEN DIŞA kur: önce handler, sonra behavior'lar ters sırayla sarılır.
            Func<Task<TResult>> next = () => handler.HandleAsync(typedCommand, cancellationToken);

            foreach (var behavior in behaviors.Reverse())
            {
                var inner = next;
                next = () => behavior.HandleAsync(typedCommand, inner, cancellationToken);
            }

            return next();
        }
    }
}
