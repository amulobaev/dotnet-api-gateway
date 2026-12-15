namespace OrdersApi.Contracts;

/// <summary>A single order line.</summary>
/// <param name="ProductId">Product ID.</param>
/// <param name="Quantity">Number of units ordered. Specify at least one.</param>
/// <param name="UnitPrice">Price per unit.</param>
public record OrderLineDto(Guid ProductId, int Quantity, double UnitPrice);
