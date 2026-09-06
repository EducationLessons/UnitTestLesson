using System.Collections.Concurrent;
using M08.LayeredDdd.Application.Ports;
using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.Events;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Infrastructure;

/// <summary>
/// ADAPTÖR: Application'ın portunu somut bir teknolojiyle uygular.
/// Bağımlılık yönü İÇERİ doğrudur — Infrastructure, Application'ı tanır;
/// Application, Infrastructure'ı TANIMAZ. Bunu mimari testle zorunlu kılacağız.
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new();

    public Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task SaveAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }
}

/// <summary>Olayları bellekte biriktiren adaptör (test/geliştirme için).</summary>
public sealed class InMemoryDomainEventPublisher : IDomainEventPublisher
{
    private readonly List<IDomainEvent> _published = [];

    public IReadOnlyList<IDomainEvent> Published => _published;

    public Task PublishAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken = default)
    {
        _published.AddRange(events);
        return Task.CompletedTask;
    }
}
