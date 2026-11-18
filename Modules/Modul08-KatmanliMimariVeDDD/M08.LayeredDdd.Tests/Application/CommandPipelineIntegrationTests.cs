using FluentAssertions;
using M08.LayeredDdd.Application;
using M08.LayeredDdd.Application.Cqrs;
using M08.LayeredDdd.Application.Ports;
using M08.LayeredDdd.Application.UseCases;
using M08.LayeredDdd.Domain.ValueObjects;
using M08.LayeredDdd.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace M08.LayeredDdd.Tests.Application;

/// <summary>
/// KONU 05 — "CQRS/MediatR handler'larını kullanım senaryosu olarak test et" (ENTEGRASYON kısmı)
///
/// Slayt: "Integration test registrations, behaviors, and serialization."
/// Burada GERÇEK bir ServiceCollection kurup üretimdeki AddApplication() metodunu çağırıyoruz.
/// Yakaladığımız hatalar unit testte GÖRÜNMEZ:
///   • handler hiç kaydedilmemiş,
///   • behavior açık generik olarak kaydedilmemiş (komut doğrulanmadan handler'a ulaşıyor),
///   • behavior SIRASI yanlış,
///   • yaşam süresi (scope) hataları.
///
/// MediatR kullanan projelerde de test AYNIDIR: AddMediatR(...) + IMediator.Send(...).
/// </summary>
public class CommandPipelineIntegrationTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 10, 0, 0, TimeSpan.Zero);

    private sealed record Harness(
        ServiceProvider Provider,
        InMemoryOrderRepository Orders,
        Mock<ICustomerDirectory> Customers);

    private static Harness CreateHarness(Action<IServiceCollection>? configure = null)
    {
        var orders = new InMemoryOrderRepository();
        var customers = new Mock<ICustomerDirectory>();
        customers
            .Setup(x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var services = new ServiceCollection();

        // Üretim kayıtları — test edilen şey BU.
        services.AddApplication();

        // Portlar: en dış altyapı bellek içi (host'un/Infrastructure'ın işi).
        services.AddSingleton<IOrderRepository>(orders);
        services.AddSingleton<IDomainEventPublisher, InMemoryDomainEventPublisher>();
        services.AddSingleton(customers.Object);
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));

        configure?.Invoke(services);

        // ValidateOnBuild + ValidateScopes: eksik bağımlılık ve scope hataları BUILD anında patlar.
        var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });

        return new Harness(provider, orders, customers);
    }

    private static PlaceOrderCommand Command(params PlaceOrderLine[] lines) =>
        new(OrderId.New(), CustomerId.New(), lines);

    [Fact]
    public void Registrations_ResolveTheExpectedHandler()
    {
        using var harness = CreateHarness().Provider;
        using var scope = harness.CreateScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<PlaceOrderCommand, PlaceOrderResult>>();

        handler.Should().BeOfType<PlaceOrderHandler>();
    }

    [Fact]
    public async Task SendAsync_WithValidCommand_FlowsThroughPipelineToHandler()
    {
        // Arrange
        var harness = CreateHarness();
        using var scope = harness.Provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        var command = Command(new PlaceOrderLine("KLAVYE-01", 2, 750m));

        // Act
        var result = await dispatcher.SendAsync(command);

        // Assert — handler gerçekten çalıştı ve portu kullandı.
        result.IsSuccessful.Should().BeTrue();
        result.Total.Should().Be(1_500m);
        (await harness.Orders.GetAsync(command.OrderId)).Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_WithInvalidCommand_IsRejectedBeforeReachingHandler()
    {
        var harness = CreateHarness();
        using var scope = harness.Provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        var command = Command(new PlaceOrderLine("", 1, 750m));

        var act = () => dispatcher.SendAsync(command);

        await act.Should().ThrowAsync<CommandValidationException>();

        // Handler'a ulaşılmadığının KANITI: ne port sorgulandı ne de kayıt yapıldı.
        harness.Customers.Verify(
            x => x.IsLoyalAsync(It.IsAny<CustomerId>(), It.IsAny<CancellationToken>()),
            Times.Never);
        (await harness.Orders.GetAsync(command.OrderId)).Should().BeNull();
    }

    [Fact]
    public async Task Behaviors_RunInRegistrationOrder_AroundTheHandler()
    {
        // Arrange — doğrulamanın ARDINDAN iki kayıt tutan behavior ekliyoruz.
        var log = new List<string>();
        var harness = CreateHarness(services =>
        {
            services.AddSingleton(log);
            services.AddScoped<ICommandPipelineBehavior<PlaceOrderCommand, PlaceOrderResult>>(
                sp => new RecordingBehavior("dış", sp.GetRequiredService<List<string>>()));
            services.AddScoped<ICommandPipelineBehavior<PlaceOrderCommand, PlaceOrderResult>>(
                sp => new RecordingBehavior("iç", sp.GetRequiredService<List<string>>()));
        });

        using var scope = harness.Provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();

        // Act
        await dispatcher.SendAsync(Command(new PlaceOrderLine("KLAVYE-01", 1, 750m)));

        // Assert — soğan kabuğu: ilk kaydedilen en dışta.
        // Burada sıralama doğrulaması MEŞRUDUR: sıra, test edilen davranışın KENDİSİDİR.
        log.Should().Equal("dış:önce", "iç:önce", "iç:sonra", "dış:sonra");
    }

    [Fact]
    public async Task SendAsync_ForCommandWithoutHandler_FailsWithClearMessage()
    {
        var harness = CreateHarness();
        using var scope = harness.Provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();

        var act = () => dispatcher.SendAsync(new UnregisteredCommand());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*UnregisteredCommand*handler*");
    }

    private sealed record UnregisteredCommand : ICommand<int>;

    private sealed class RecordingBehavior(string name, List<string> log)
        : ICommandPipelineBehavior<PlaceOrderCommand, PlaceOrderResult>
    {
        public async Task<PlaceOrderResult> HandleAsync(
            PlaceOrderCommand command, Func<Task<PlaceOrderResult>> next, CancellationToken cancellationToken = default)
        {
            log.Add($"{name}:önce");
            var result = await next();
            log.Add($"{name}:sonra");
            return result;
        }
    }
}
