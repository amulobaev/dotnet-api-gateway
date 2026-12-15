using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Contracts;

/// <summary>Request to update a product. All fields are optional.</summary>
public record UpdateProductRequest(
    [MinLength(1)] string? Name,
    string? Description,
    [Range(0, double.MaxValue)] double? Price,
    Guid? CategoryId);
