using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Domain.Events;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Application.Ports;

/// <summary>
/// PORT: Application katmanının ihtiyaç duyduğu yetenek.
/// Uygulaması (adapter) Infrastructure katmanındadır — bağımlılık İÇERİ doğru akar.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken = default);

    Task SaveAsync(Order order, CancellationToken cancellationToken = default);
}

/// <summary>Müşteri bilgisi portu.</summary>
public interface ICustomerDirectory
{
    Task<bool> IsLoyalAsync(CustomerId customerId, CancellationToken cancellationToken = default);
}

/// <summary>Alan olaylarını dışarı yayınlayan port.</summary>
public interface IDomainEventPublisher
{
    Task PublishAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken = default);
}
