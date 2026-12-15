using Microsoft.Extensions.Http.Resilience;
using OrdersApi.Client;
using Refit;

namespace ApiGateway;

public static class OrdersClientRegistration
{
    public static IHttpClientBuilder AddOrdersClient(this IServiceCollection services, Uri baseAddress)
    {
        var client = services.AddRefitGeneratedClient<IOrdersApi>()
            .ConfigureHttpClient(http => http.BaseAddress = baseAddress);

        // OrdersApi can commit a write before the gateway receives its response.
        client.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
        return client;
    }
}
