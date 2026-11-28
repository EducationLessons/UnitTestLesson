using M12.Clean.Application.Orders;

namespace M12.Clean.Api.Endpoints;

/// <summary>Minimal API: her uç nokta tek bir kullanım senaryosu handler'ını çağırır.</summary>
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders");

        group.MapPost("/", async (PlaceOrderCommand command, PlaceOrderHandler handler, CancellationToken ct) =>
        {
            var order = await handler.HandleAsync(command, ct);
            return TypedResults.Created($"/api/orders/{order.Id}", order);
        });

        group.MapGet("/{id:int}", async (int id, GetOrderHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(id, ct)));

        group.MapPost("/{id:int}/cancel", async (int id, CancelOrderHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, ct);
            return TypedResults.NoContent();
        });

        return app;
    }
}
