using System.ComponentModel.DataAnnotations;

namespace OrdersApi.Contracts;

/// <summary>Request to create an order.</summary>
/// <param name="CustomerId">Customer ID.</param>
/// <param name="Lines">Order lines. Include at least one line.</param>
public record CreateOrderRequest(Guid CustomerId, [MinLength(1)] List<OrderLineDto> Lines);
