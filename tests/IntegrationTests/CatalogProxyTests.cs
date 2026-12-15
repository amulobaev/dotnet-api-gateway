using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ProductsApi.Contracts;
using Xunit;

namespace IntegrationTests;

public class CatalogProxyTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/categories", 2)]
    [InlineData("/api/products?inStock=false", 1)]
    [InlineData("/api/products?inStock=true&search=USB-C", 2)]
    [InlineData("/api/products?search=4K%20Monitor", 1)]
    public async Task Yarp_PreservesTheRouteQueryAndResponse(string path, int expectedCount)
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();
        using var provider = app.Products.CreateClient();

        var expected = await provider.GetFromJsonAsync<JsonArray>(path, Token);
        var actual = await gateway.GetFromJsonAsync<JsonArray>(path, Token);

        Assert.NotNull(actual);
        Assert.Equal(expectedCount, actual.Count);
        Assert.True(JsonNode.DeepEquals(expected, actual));
    }

    [Fact]
    public async Task StockUpdate_RejectsNegativeQuantityAndAcceptsZero()
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();
        using var provider = app.Products.CreateClient();
        const string path = "/api/products/dddddddd-0000-0000-0000-000000000001";
        var before = await provider.GetFromJsonAsync<ProductDetailDto>(path, Token);
        Assert.NotNull(before);
        Assert.True(before.StockQuantity > 0);

        using var invalid = await gateway.PutAsJsonAsync(path + "/stock", new { quantity = -1 }, Token);
        await ApiAssert.ProblemAsync(invalid, HttpStatusCode.BadRequest, "Quantity");
        Assert.Equal(before, await provider.GetFromJsonAsync<ProductDetailDto>(path, Token));

        using var valid = await gateway.PutAsJsonAsync(path + "/stock", new { quantity = 0 }, Token);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        var after = await provider.GetFromJsonAsync<ProductDetailDto>(path, Token);
        Assert.NotNull(after);
        Assert.Equal(0, after.StockQuantity);
    }

    [Theory]
    [InlineData("", 10, 1, "Name")]
    [InlineData("Lamp", -1, 1, "Price")]
    [InlineData("Lamp", 10, -1, "StockQuantity")]
    public async Task InvalidProduct_ReturnsValidationProblem(string name, double price, int stockQuantity, string field)
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();

        using var response = await gateway.PostAsJsonAsync("/api/products", new { name, price, stockQuantity }, Token);

        await ApiAssert.ProblemAsync(response, HttpStatusCode.BadRequest, field);
    }

    [Fact]
    public async Task UnknownProduct_UsesTheProvidersProblemResponse()
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();

        using var response = await gateway.GetAsync($"/api/products/{Guid.NewGuid()}", Token);

        var problem = await ApiAssert.ProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal("Product not found.", problem.GetProperty("title").GetString());
    }
}
