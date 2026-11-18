using M07.WebApp.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace M07.WebApp.Endpoints;

/// <summary>Stok bilgisi yanıtı.</summary>
public sealed record StockResponse(int ProductId, int Available, bool IsLow);

/// <summary>
/// KONU 07 — "Minimal API uç noktalarını doğru seviyede test edin"
///
/// PÜF NOKTASI: handler'ı ADLANDIRILMIŞ bir metoda çıkarın.
/// Böylece:
///   • handler mantığını UNIT test edebilirsiniz (aşağıdaki gibi),
///   • routing / model binding / filtreler / middleware için ENTEGRASYON testi yazarsınız (Modül 09).
///
/// TypedResults kullanmak dönüş tipini de test edilebilir kılar.
/// </summary>
public static class StockEndpoints
{
    /// <summary>Bu eşiğin altındaki stok "düşük" sayılır.</summary>
    public const int LowStockThreshold = 5;

    /// <summary>Uç noktaları uygulamaya bağlar.</summary>
    public static void MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/stock/{id:int}", GetStockAsync).WithName("GetStock");
    }

    /// <summary>
    /// SAF handler: doğrudan çağrılabilir, doğrudan test edilebilir.
    /// HttpContext'e ihtiyaç duymaz.
    /// </summary>
    public static async Task<Results<Ok<StockResponse>, NotFound>> GetStockAsync(
        int id,
        IProductRepository repository,
        CancellationToken cancellationToken)
    {
        var product = await repository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(
            new StockResponse(product.Id, product.Stock, product.Stock < LowStockThreshold));
    }
}
