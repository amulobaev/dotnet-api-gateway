using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace IntegrationTests;

internal static class ApiAssert
{
    public static async Task<JsonElement> ProblemAsync(
        HttpResponseMessage response, HttpStatusCode expected, string? field = null)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("type").GetString()));

        if (field is not null)
        {
            var messages = problem.GetProperty("errors").GetProperty(field).EnumerateArray();
            Assert.Contains(messages, message => !string.IsNullOrWhiteSpace(message.GetString()));
        }

        return problem;
    }
}
