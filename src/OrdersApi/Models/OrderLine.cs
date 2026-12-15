namespace OrdersApi.Models;

/// <summary>A product, its quantity and its price at the time of the order.</summary>
public class OrderLine
{
    /// <summary>Product ID.</summary>
    public Guid ProductId { get; init; }

    /// <summary>Number of units ordered. Specify at least one.</summary>
    public int Quantity { get; init; }

    /// <summary>Unit price when the order was placed.</summary>
    public double UnitPrice { get; init; }
}
