using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace IntegrationTests;

public class OpenApiTests
{
    [Theory]
    [InlineData("Generated")]
    [InlineData("Cli")]
    [InlineData("SourceGenerator")]
    public async Task OrdersApi_MatchesTheCommittedClientContract(string client)
    {
        await using var app = new GatewayFactory();
        using var provider = app.Orders.CreateClient();
        var token = TestContext.Current.CancellationToken;
        var path = Path.Combine(AppContext.BaseDirectory, "Contracts", client + ".json");
        var snapshot = JsonNode.Parse(await File.ReadAllTextAsync(path, token));

        var current = await provider.GetFromJsonAsync<JsonObject>("/swagger/v1/swagger.json", token);

        Assert.True(JsonNode.DeepEquals(snapshot, current),
            $"OrdersApi.Client.{client}/swagger.json differs from OrdersApi. Review the contract change in docs/client-generation.md.");
    }
}
