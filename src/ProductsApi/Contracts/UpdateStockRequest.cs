using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Contracts;

/// <summary>Request to set the stock quantity.</summary>
public record UpdateStockRequest
{
    /// <summary>New stock level. Zero marks the product as out of stock.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity must be non-negative.")]
    public int Quantity { get; init; }
}
