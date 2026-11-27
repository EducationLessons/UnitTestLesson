using M08.LayeredDdd.Application.Cqrs;
using M08.LayeredDdd.Application.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace M08.LayeredDdd.Application;

/// <summary>
/// Application katmanının DI kayıtları.
///
/// "Kayıt doğru mu?" sorusu bir UNIT test sorusu değildir: yanlış kayıt
/// ancak gerçek bir konteynerle çalışınca ortaya çıkar. Bu yüzden
/// Tests/Application/CommandPipelineIntegrationTests bu metodu GERÇEK ServiceCollection ile çağırır.
///
/// Portlar (IOrderRepository vb.) burada kaydedilmez — onlar Infrastructure'ın/host'un işidir.
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();

        // Handler'lar
        services.AddScoped<ICommandHandler<PlaceOrderCommand, PlaceOrderResult>, PlaceOrderHandler>();

        // Doğrulayıcılar
        services.AddSingleton<ICommandValidator<PlaceOrderCommand>, PlaceOrderCommandValidator>();

        // Pipeline behavior'ları — AÇIK GENERİK kayıt: her komut için geçerli.
        // Kayıt sırası = çalışma sırası (ilk kaydedilen en dışta).
        services.AddScoped(typeof(ICommandPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
