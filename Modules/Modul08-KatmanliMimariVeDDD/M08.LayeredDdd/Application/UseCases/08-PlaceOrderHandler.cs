using M08.LayeredDdd.Application.Ports;
using M08.LayeredDdd.Domain.Entities;
using M08.LayeredDdd.Application.Cqrs;
using M08.LayeredDdd.Domain.ValueObjects;

namespace M08.LayeredDdd.Application.UseCases;

/// <summary>
/// Sipariş verme komutu (CQRS: Command).
/// <see cref="ICommand{TResult}"/> sayesinde <see cref="ICommandDispatcher"/> üzerinden de gönderilebilir.
/// </summary>
public sealed record PlaceOrderCommand(OrderId OrderId, CustomerId CustomerId, IReadOnlyList<PlaceOrderLine> Lines)
    : ICommand<PlaceOrderResult>;

/// <summary>Komut içindeki satır.</summary>
public sealed record PlaceOrderLine(string ProductCode, int Quantity, decimal UnitPrice);

/// <summary>Kullanım senaryosu sonucu.</summary>
public sealed record PlaceOrderResult(bool IsSuccessful, OrderId? OrderId, decimal Total, string? Error)
{
    public static PlaceOrderResult Success(OrderId id, decimal total) => new(true, id, total, null);

    public static PlaceOrderResult Failure(string error) => new(false, null, 0m, error);
}

/// <summary>
/// KONU 04–05 — "Application testleri kullanım senaryolarını doğrular" ve
///              "CQRS/MediatR handler'larını kullanım senaryosu olarak test et"
///
/// Handler'ın SORUMLULUĞU ORKESTRASYONDUR:
///   • komutu doğrula,
///   • aggregate'i kur/yükle,
///   • ALAN davranışını çağır (iş kuralı BURADA DEĞİL),
///   • port üzerinden kaydet,
///   • olayları yayınla,
///   • sonucu döndür.
///
/// Test ederken handler'ı DOĞRUDAN new'leriz. Pipeline (behavior, kayıt,
/// serileştirme) ayrı bir ENTEGRASYON testinin konusudur — bkz. Application/Cqrs.
/// </summary>
public sealed class PlaceOrderHandler(
    IOrderRepository orderRepository,
    ICustomerDirectory customerDirectory,
    IDomainEventPublisher eventPublisher,
    TimeProvider timeProvider) : ICommandHandler<PlaceOrderCommand, PlaceOrderResult>
{
    /// <summary>Sadık müşteriler bu limite kadar sipariş verebilir.</summary>
    public static readonly decimal LoyalCustomerLimit = 500_000m;

    /// <summary>Sadık olmayan müşteriler için düşük limit.</summary>
    public static readonly decimal StandardCustomerLimit = 50_000m;

    public async Task<PlaceOrderResult> HandleAsync(
        PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // 1) GİRDİ DOĞRULAMA — kullanım senaryosu seviyesinde.
        if (command.Lines.Count == 0)
        {
            return PlaceOrderResult.Failure("Sipariş en az bir satır içermelidir.");
        }

        // 2) YETKİ / POLİTİKA — port üzerinden alınan bilgiye dayanır.
        var isLoyal = await customerDirectory.IsLoyalAsync(command.CustomerId, cancellationToken);
        var limit = isLoyal ? LoyalCustomerLimit : StandardCustomerLimit;

        // 3) ALAN DAVRANIŞI — kurallar aggregate'in içinde.
        var order = new Order(command.OrderId, command.CustomerId);

        try
        {
            foreach (var line in command.Lines)
            {
                order.AddLine(line.ProductCode, line.Quantity, new Money(line.UnitPrice, "TRY"));
            }

            if (order.Total.Amount > limit)
            {
                return PlaceOrderResult.Failure(
                    $"Sipariş tutarı {limit:0} TL limitini aşıyor.");
            }

            order.Place(timeProvider.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            // Alan katmanının kural ihlallerini kullanım senaryosu sonucuna çeviriyoruz.
            return PlaceOrderResult.Failure(exception.Message);
        }

        // 4) KALICILIK — port üzerinden.
        await orderRepository.SaveAsync(order, cancellationToken);

        // 5) OLAY YAYINI — kaydetmeden SONRA.
        await eventPublisher.PublishAsync(order.DequeueEvents(), cancellationToken);

        return PlaceOrderResult.Success(order.Id, order.Total.Amount);
    }
}
