using Microsoft.AspNetCore.Mvc;
using OrdersApi.Client;

namespace ApiGateway.Controllers;

/// <summary>Exposes the public orders API and calls OrdersApi through Refit.</summary>
[ApiController]
[Route("api/orders")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout, "application/problem+json")]
[Tags("Orders (via Refit)")]
public class OrdersController : ControllerBase
{
    private readonly IOrdersApi _ordersApi;

    /// <inheritdoc/>
    public OrdersController(IOrdersApi ordersApi)
    {
        _ordersApi = ordersApi;
    }

    /// <summary>List orders</summary>
    [HttpGet]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ICollection<OrderSummaryDto>>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> GetOrders(
        [FromQuery] string? status,
        [FromQuery] Guid? customerId)
    {
        // Refit omits null query params — null-forgiving is safe here
        var orders = await _ordersApi.GetOrders(status!, customerId);
        return Ok(orders);
    }

    /// <summary>Create an order</summary>
    [HttpPost]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status201Created, "application/json")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest body)
    {
        var order = await _ordersApi.CreateOrder(body);
        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
    }

    /// <summary>Get an order</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetOrder(Guid id)
    {
        var order = await _ordersApi.GetOrder(id);
        return Ok(order);
    }

    /// <summary>Cancel an order</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CancelOrder(Guid id)
    {
        await _ordersApi.CancelOrder(id);
        return NoContent();
    }

    /// <summary>Update an order's status</summary>
    [HttpPut("{id:guid}/status")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest body)
    {
        var order = await _ordersApi.UpdateStatus(id, body);
        return Ok(order);
    }
}
