namespace ProductsApi.Models;

/// <summary>A category of products in the catalog.</summary>
public class Category
{
    /// <summary>Unique category ID.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Category name.</summary>
    public required string Name { get; set; }
}
