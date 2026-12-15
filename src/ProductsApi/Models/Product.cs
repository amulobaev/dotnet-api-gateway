namespace ProductsApi.Models;

/// <summary>A product in the catalog.</summary>
public class Product
{
    /// <summary>Unique product ID.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Product name.</summary>
    public required string Name { get; set; }

    /// <summary>Product description.</summary>
    public string? Description { get; set; }

    /// <summary>Product price.</summary>
    public double Price { get; set; }

    /// <summary>Number of units in stock.</summary>
    public int StockQuantity { get; set; }

    /// <summary>ID of the product's category.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Stock keeping unit (SKU).</summary>
    public string? Sku { get; set; }

    /// <summary>Creation date and time in UTC.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Date and time of the last update in UTC.</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
