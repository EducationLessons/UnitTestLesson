using M11.Layered.Core.Dtos;
using M11.Layered.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace M11.Layered.API.Controllers;

/// <summary>İnce controller: isteği servise iletir, sonucu HTTP'ye çevirir.</summary>
[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Place(PlaceOrderRequest request)
    {
        var order = await orderService.PlaceOrderAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id) => await orderService.GetByIdAsync(id);

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        await orderService.CancelOrderAsync(id);
        return NoContent();
    }
}
