using System.ComponentModel.DataAnnotations;
using OrdersApi.Contracts;
using Xunit;

namespace OrdersApi.UnitTests.Contracts;

public class OrderValidationTests
{
    [Theory]
    [InlineData(0, 1, "Quantity")]
    [InlineData(-1, 1, "Quantity")]
    [InlineData(1, -0.01, "UnitPrice")]
    public void OrderLine_RejectsInvalidValues(int quantity, double price, string field)
    {
        var line = new OrderLineDto { Quantity = quantity, UnitPrice = price };

        var error = Assert.Single(Validate(line));

        Assert.Contains(field, error.MemberNames);
    }

    [Fact]
    public void OrderLine_AllowsOneFreeItem()
    {
        Assert.Empty(Validate(new OrderLineDto { Quantity = 1, UnitPrice = 0 }));
    }

    [Fact]
    public void CreateOrder_RequiresAtLeastOneLine()
    {
        var error = Assert.Single(Validate(new CreateOrderRequest()));

        Assert.Contains("Lines", error.MemberNames);
    }

    [Fact]
    public void CreateOrder_ReportsIndexOfNullLine()
    {
        var request = new CreateOrderRequest { Lines = [new OrderLineDto { Quantity = 1 }, null!] };

        var error = Assert.Single(Validate(request));

        Assert.Contains("Lines[1]", error.MemberNames);
    }

    private static List<ValidationResult> Validate(object value)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), errors, validateAllProperties: true);
        return errors;
    }
}
