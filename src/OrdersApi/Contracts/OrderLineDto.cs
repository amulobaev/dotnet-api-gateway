using System.ComponentModel.DataAnnotations;

namespace OrdersApi.Contracts;

/// <summary>A single order line.</summary>
public record OrderLineDto
{
    /// <summary>Product ID.</summary>
    public Guid ProductId { get; init; }

    /// <summary>Number of units ordered. Specify at least one.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least one.")]
    public int Quantity { get; init; }

    /// <summary>Price per unit. Zero is allowed.</summary>
    [Range(0, double.MaxValue, ErrorMessage = "Unit price must be non-negative.")]
    public double UnitPrice { get; init; }
}
