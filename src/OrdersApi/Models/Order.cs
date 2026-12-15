namespace OrdersApi.Models;

/// <summary>An order and its line items.</summary>
public class Order
{
    /// <summary>Order ID.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Customer ID.</summary>
    public Guid CustomerId { get; init; }

    /// <summary>Current order status.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    /// <summary>Order lines.</summary>
    public List<OrderLine> Lines { get; init; } = [];

    /// <summary>Sum of the quantity times the unit price for each line.</summary>
    public double Total => Lines.Sum(l => l.Quantity * l.UnitPrice);

    /// <summary>Creation date and time.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
