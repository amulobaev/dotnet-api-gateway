namespace ProductsApi.Contracts;

/// <summary>Product summary.</summary>
public record ProductSummaryDto(
    Guid Id,
    string Name,
    double Price,
    int StockQuantity,
    Guid CategoryId);
