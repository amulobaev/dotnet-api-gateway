using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace IntegrationTests;

public class OrderGatewayTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refit_ForwardsBothFiltersAndReturnsTheProviderResponse()
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();
        using var provider = app.Orders.CreateClient();
        const string query = "/api/orders?status=Pending&customerId=11111111-0000-0000-0000-000000000001";

        var expected = await provider.GetFromJsonAsync<JsonArray>(query, Token);
        var actual = await gateway.GetFromJsonAsync<JsonArray>(query, Token);

        Assert.NotNull(actual);
        Assert.Equal("Pending", Assert.Single(actual)!["status"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(expected, actual));
        var otherCustomer = await gateway.GetFromJsonAsync<JsonArray>(
            "/api/orders?status=Pending&customerId=11111111-0000-0000-0000-000000000002", Token);
        Assert.NotNull(otherCustomer);
        Assert.Empty(otherCustomer);
    }

    [Fact]
    public async Task CreatedOrder_HasAPublicLocationAndPersistsStatusChanges()
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();
        using var provider = app.Orders.CreateClient();
        var body = new
        {
            customerId = Guid.NewGuid(),
            lines = new[] { new { productId = Guid.NewGuid(), quantity = 2, unitPrice = 12.50 } }
        };

        using var created = await gateway.PostAsJsonAsync("/api/orders", body, Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var order = await created.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(25, order.GetProperty("total").GetDecimal());
        var path = $"/api/orders/{order.GetProperty("id").GetGuid()}";
        Assert.Equal(new Uri(gateway.BaseAddress!, path), created.Headers.Location);

        using var confirmed = await gateway.PutAsJsonAsync(path + "/status", new { status = "Confirmed" }, Token);
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var current = await provider.GetFromJsonAsync<JsonElement>(path, Token);
        Assert.Equal("Confirmed", current.GetProperty("status").GetString());

        using var cancelled = await gateway.DeleteAsync(path, Token);
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        var final = await gateway.GetFromJsonAsync<JsonElement>(path, Token);
        Assert.Equal("Cancelled", final.GetProperty("status").GetString());

        using var repeated = await gateway.DeleteAsync(path, Token);
        await ApiAssert.ProblemAsync(repeated, HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("[]", "Lines")]
    [InlineData("[null]", "Lines[0]")]
    [InlineData("""[{"quantity":0,"unitPrice":1}]""", "Lines[0].Quantity")]
    [InlineData("""[{"quantity":1,"unitPrice":-0.01}]""", "Lines[0].UnitPrice")]
    public async Task InvalidOrder_ReportsTheFieldAndDoesNotPersist(string lines, string field)
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();
        using var provider = app.Orders.CreateClient();
        var customerId = Guid.NewGuid();
        var request = new { customerId, lines = JsonNode.Parse(lines) };

        using var direct = await provider.PostAsJsonAsync("/api/orders", request, Token);
        using var forwarded = await gateway.PostAsJsonAsync("/api/orders", request, Token);

        await ApiAssert.ProblemAsync(direct, HttpStatusCode.BadRequest, field);
        await ApiAssert.ProblemAsync(forwarded, HttpStatusCode.BadRequest, field);
        var saved = await provider.GetFromJsonAsync<JsonArray>($"/api/orders?customerId={customerId}", Token);
        Assert.NotNull(saved);
        Assert.Empty(saved);
    }

    [Fact]
    public async Task UnknownOrder_ReturnsPublicNotFoundProblem()
    {
        await using var app = new GatewayFactory();
        using var gateway = app.CreateClient();

        using var response = await gateway.GetAsync($"/api/orders/{Guid.NewGuid()}", Token);

        var problem = await ApiAssert.ProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal("Order not found.", problem.GetProperty("title").GetString());
    }
}
