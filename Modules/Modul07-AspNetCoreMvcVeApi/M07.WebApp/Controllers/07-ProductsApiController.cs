using M07.WebApp.Data;
using M07.WebApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace M07.WebApp.Controllers;

/// <summary>
/// KONU 06 — "API controller CRUD sözleşmesini doğrula"
///
/// Doğrulanacaklar: DURUM KODU, GÖVDE, oluşturulan kaynağın LOCATION'ı,
/// eksik kaynak ve çakışma davranışı. İç çağrı sırası DEĞİL.
/// </summary>
[ApiController]
[Route("api/products")]
public sealed class ProductsApiController(IProductRepository repository) : ControllerBase
{
    /// <summary>GET /api/products → 200 + liste</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductViewModel>>> GetAll(CancellationToken cancellationToken)
    {
        var products = await repository.ListAsync(cancellationToken);

        return Ok(products.Select(p => new ProductViewModel(p.Id, p.Name, p.Price, p.Stock)).ToList());
    }

    /// <summary>GET /api/products/{id} → 200 veya 404</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductViewModel>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await repository.GetAsync(id, cancellationToken);

        return product is null
            ? NotFound()
            : Ok(new ProductViewModel(product.Id, product.Name, product.Price, product.Stock));
    }

    /// <summary>POST /api/products → 201 + Location başlığı</summary>
    [HttpPost]
    public async Task<ActionResult<ProductViewModel>> Create(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        if (request.Price <= 0)
        {
            // ProblemDetails: API'ler için standart hata gövdesi (RFC 9457).
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { [nameof(request.Price)] = ["Fiyat pozitif olmalıdır."] }));
        }

        var created = await repository.AddAsync(request.Name, request.Price, request.Stock, cancellationToken);

        var model = new ProductViewModel(created.Id, created.Name, created.Price, created.Stock);

        // CreatedAtAction: 201 döner VE Location başlığını doldurur.
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, model);
    }

    /// <summary>PUT /api/products/{id} → 204 veya 404 (idempotent)</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var updated = await repository.UpdateAsync(
            id, request.Name, request.Price, request.Stock, cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    /// <summary>DELETE /api/products/{id} → 204 veya 404</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);

        return deleted ? NoContent() : NotFound();
    }
}
