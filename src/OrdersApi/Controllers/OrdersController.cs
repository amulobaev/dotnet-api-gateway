using Microsoft.AspNetCore.Mvc;
using OrdersApi.Contracts;
using OrdersApi.Models;
using OrdersApi.Repositories;

namespace OrdersApi.Controllers;

/// <summary>Manage orders.</summary>
[ApiController]
[Route("api/orders")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
[Tags("Orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _repository;

    /// <inheritdoc/>
    public OrdersController(IOrderRepository repository)
    {
        _repository = repository;
    }

    /// <summary>List orders</summary>
    /// <param name="status">Filter by Pending, Confirmed, Shipped or Cancelled.</param>
    /// <param name="customerId">Filter by customer ID.</param>
    [HttpGet]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<IEnumerable<OrderSummaryDto>>(StatusCodes.Status200OK, "application/json")]
    public IActionResult GetOrders([FromQuery] string? status, [FromQuery] Guid? customerId)
    {
        var orders = _repository.GetAll(status, customerId);
        return Ok(orders.Select(ToSummary));
    }

    /// <summary>Get an order by ID</summary>
    /// <param name="id">Order ID.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public IActionResult GetOrder(Guid id)
    {
        var order = _repository.GetById(id);
        return order is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.")
            : Ok(ToDetail(order));
    }

    /// <summary>Create an order</summary>
    /// <param name="request">Customer and line items for the new order.</param>
    [HttpPost]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public IActionResult CreateOrder([FromBody] CreateOrderRequest request)
    {
        var order = new Order
        {
            CustomerId = request.CustomerId,
            Lines = request.Lines
                .Select(l => new OrderLine { ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = l.UnitPrice })
                .ToList()
        };

        _repository.Add(order);
        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, ToDetail(order));
    }

    /// <summary>Update an order's status</summary>
    /// <param name="id">Order ID.</param>
    /// <param name="request">Set the status to Confirmed, Shipped or Cancelled.</param>
    /// <remarks>
    /// Confirm a pending order before shipping it. You can cancel a pending or confirmed order.
    /// </remarks>
    [HttpPut("{id:guid}/status")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public IActionResult UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request)
    {
        var order = _repository.GetById(id);
        if (order is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.");

        var newStatus = Enum.Parse<OrderStatus>(request.Status.ToString());

        if (!IsValidTransition(order.Status, newStatus))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Invalid order status transition.");

        _repository.UpdateStatus(id, newStatus);
        return Ok(ToDetail(order));
    }

    /// <summary>Cancel an order</summary>
    /// <param name="id">Order ID.</param>
    /// <remarks>Orders that have already shipped or been cancelled cannot be cancelled again.</remarks>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public IActionResult CancelOrder(Guid id)
    {
        var order = _repository.GetById(id);
        if (order is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found.");

        if (order.Status is OrderStatus.Shipped or OrderStatus.Cancelled)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Order cannot be cancelled in its current state.");

        _repository.UpdateStatus(id, OrderStatus.Cancelled);
        return NoContent();
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private static bool IsValidTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending,   OrderStatus.Confirmed)  => true,
        (OrderStatus.Confirmed, OrderStatus.Shipped)    => true,
        (OrderStatus.Pending,   OrderStatus.Cancelled)  => true,
        (OrderStatus.Confirmed, OrderStatus.Cancelled)  => true,
        _ => false
    };

    private static OrderSummaryDto ToSummary(Order o) =>
        new(o.Id, o.CustomerId, o.Status, o.Total, o.CreatedAt);

    private static OrderDetailDto ToDetail(Order o) =>
        new(o.Id, o.CustomerId, o.Status, o.Total, o.CreatedAt,
            o.Lines.Select(l => new OrderLineDto
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList());
}
