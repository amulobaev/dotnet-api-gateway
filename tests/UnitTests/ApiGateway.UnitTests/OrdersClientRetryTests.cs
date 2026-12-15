using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.UnitTests;

public class OrdersClientRetryTests
{
    [Theory]
    [InlineData("GET", 2, HttpStatusCode.OK)]
    [InlineData("POST", 1, HttpStatusCode.ServiceUnavailable)]
    [InlineData("PUT", 1, HttpStatusCode.ServiceUnavailable)]
    [InlineData("DELETE", 1, HttpStatusCode.ServiceUnavailable)]
    public async Task TransientFailure_RetriesReadsOnly(string method, int attempts, HttpStatusCode status)
    {
        var services = new ServiceCollection();
        var handler = new FailOnceHandler();
        var registration = services.AddOrdersClient(new Uri("http://orders.test"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();
        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(registration.Name);
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/orders");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(attempts, handler.Calls);
        Assert.Equal(status, response.StatusCode);
    }

    private sealed class FailOnceHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            var response = new HttpResponseMessage(Calls == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)
            {
                RequestMessage = request
            };
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
            return Task.FromResult(response);
        }
    }
}
