using System.ComponentModel.DataAnnotations;
using ProductsApi.Contracts;
using Xunit;

namespace ProductsApi.UnitTests.Contracts;

public class UpdateStockRequestTests
{
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(int.MaxValue, true)]
    public void Quantity_AcceptsOnlyNonNegativeValues(int quantity, bool expected)
    {
        var request = new UpdateStockRequest { Quantity = quantity };
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, true);

        Assert.Equal(expected, valid);
        if (!expected)
            Assert.Contains(nameof(request.Quantity), Assert.Single(errors).MemberNames);
    }
}
