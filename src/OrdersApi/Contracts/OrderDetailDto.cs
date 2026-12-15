using OrdersApi.Models;

namespace OrdersApi.Contracts;

/// <summary>Order details, including individual lines.</summary>
/// <param name="Id">Order ID.</param>
/// <param name="CustomerId">Customer ID.</param>
/// <param name="Status">Current order status.</param>
/// <param name="Total">Order total.</param>
/// <param name="CreatedAt">Creation date and time.</param>
/// <param name="Lines">Order lines.</param>
public record OrderDetailDto(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    double Total,
    DateTimeOffset CreatedAt,
    List<OrderLineDto> Lines);
