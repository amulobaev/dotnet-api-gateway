using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Yarp.ReverseProxy.Forwarder;

namespace IntegrationTests;

public sealed class GatewayFactory : WebApplicationFactory<ApiGateway.Program>
{
    // The controllers identify the provider assemblies without exposing their internal Program classes.
    public WebApplicationFactory<OrdersApi.Controllers.OrdersController> Orders { get; } = new();
    public WebApplicationFactory<ProductsApi.Controllers.ProductsController> Products { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Keep the generated client, its resilience pipeline and the configured YARP routes.
            // Replace only the network transports with the two providers' in-memory servers.
            services.PostConfigureAll<HttpClientFactoryOptions>(options =>
                options.HttpMessageHandlerBuilderActions.Add(http => http.PrimaryHandler = Orders.Server.CreateHandler()));
            services.AddSingleton<IForwarderHttpClientFactory>(_ => new CatalogForwarder(Products.Server));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Products.DisposeAsync();
        await Orders.DisposeAsync();
    }

    private sealed class CatalogForwarder(TestServer server) : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) =>
            new(server.CreateHandler());
    }
}
