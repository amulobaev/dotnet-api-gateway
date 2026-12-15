namespace ProductsApi.Contracts;

/// <summary>Full product details.</summary>
public record ProductDetailDto(
    Guid Id,
    string Name,
    double Price,
    int StockQuantity,
    Guid CategoryId,
    string? Description,
    string? Sku,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
