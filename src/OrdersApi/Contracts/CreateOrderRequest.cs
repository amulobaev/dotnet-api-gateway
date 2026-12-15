using System.ComponentModel.DataAnnotations;

namespace OrdersApi.Contracts;

/// <summary>Request to create an order.</summary>
public record CreateOrderRequest : IValidatableObject
{
    /// <summary>Customer ID.</summary>
    public Guid CustomerId { get; init; }

    /// <summary>Order lines. Include at least one line.</summary>
    [Required, MinLength(1, ErrorMessage = "An order must contain at least one line.")]
    public List<OrderLineDto> Lines { get; init; } = [];

    /// <inheritdoc/>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var i = 0; i < Lines.Count; i++)
        {
            if (Lines[i] is null)
                yield return new ValidationResult("An order line cannot be null.", [$"{nameof(Lines)}[{i}]"]);
        }
    }
}
