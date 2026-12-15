# Why this example exists

A consumer needs one more filter on a list of orders. How many releases should that take?

This project grew out of maintaining HTTP integrations across .NET services. In the workflow that prompted the experiment, a provider change could mean regenerating an NSwag client, publishing a new NuGet package, updating the consumer's package reference and then changing the calling code. Some gateway actions also repeated the downstream route, parameters and response shape just to pass data through.

Those steps made sense when several applications shared a client with its own release cycle. For a single consumer, even a small change could require coordinating a client release with an application release before the updated client reached the application.

The sample uses orders and products to explore two decisions independently.

1. **Who builds the client?** Can a consumer adopt an API change by reviewing a versioned OpenAPI document and generating its own client?
2. **Who owns the HTTP response?** Which endpoints need gateway code, and which can the gateway forward directly?

[Run the example and compare the responses](walkthrough.md) · [Compare MSBuild and CLI generation](client-generation.md)

## Follow one change from provider to consumer

Consider the optional `status` filter already present in [OrdersApi](../src/OrdersApi/Controllers/OrdersController.cs). Imagine adopting it in a gateway that previously listed every order.

| Step | A separately released client | The default build in this repository |
| --- | --- | --- |
| Describe the change | The provider exposes the new query parameter. | The provider exposes the same parameter in OpenAPI. |
| Deliver it to the caller | Regenerate, version and publish the client package. | Review the updated [schema](../src/OrdersApi.Client.Generated/swagger.json) in the consumer's change. |
| Compile the caller | Upgrade the package and update the call. | Refitter generates the interface during the build. Update the call against that interface. |
| Verify the result | Exercise the actual HTTP request. | Compare the filtered response through the gateway with the provider's response. |

The original workflow bundled three choices together. Teams can choose the generator, distribution mechanism and testing strategy independently. An NSwag client can also expose an interface for tests. A Refit client can also ship as a package.

Here the gateway takes a project reference. Refitter reads a local file, so a client build needs no running OrdersApi. Refit supplies the HTTP implementation of `IOrdersApi`. The [gateway registration](../src/ApiGateway/OrdersClientRegistration.cs) sets the base address and resilience policy in one place. A reviewer can inspect the schema change and its use by the caller together.

**The cost moves to the consumer.** A successful build only proves that the caller compiles against the checked-in snapshot. If the running provider changes, the build can stay green while the request fails. The [contract update guide](client-generation.md#review-a-contract-change) explains how to check both sides.

## Decide whether the gateway needs a client

```mermaid
flowchart LR
    Caller["HTTP caller"] -->|"/api/orders"| Orders["Gateway controller"]
    Orders --> Client["IOrdersApi via Refit"]
    Client --> OrdersApi["OrdersApi"]
    Caller -->|"/api/products or /api/categories"| Proxy["YARP route"]
    Proxy --> ProductsApi["ProductsApi"]
```

### Orders need a public response policy

The [gateway controller](../src/ApiGateway/Controllers/OrdersController.cs) chooses the actions exposed to callers. When an order is created, it constructs the public `Location` header using its own route. The [orders exception filter](../src/ApiGateway/OrdersApiExceptionFilter.cs) translates client failures into public `ProblemDetails` responses. For example, a rejected cancellation returns HTTP 409 without exposing the provider's diagnostics.

The gateway still uses generated order DTOs in its public action signatures. That saves mapping code, but a change to a generated property can also change the public response. If the two APIs need independent release cycles, define separate public DTOs and map them at this boundary.

### Products only need routing

For a request such as `GET /api/products?inStock=true`, the gateway has no business decision to make. [Two YARP routes](../src/ApiGateway/appsettings.json) send product and category requests to ProductsApi. The provider owns filtering and serialization. A new query option can pass through without another controller action or generated client.

A useful review question is **what behavior would disappear if we replaced this controller with a route?** If the action combines several calls, derives a value from the caller's identity or translates errors into a public contract, keep that behavior explicit. If it only copies fields and forwards the same response, start with a route. Check access policies and required headers before changing an existing endpoint.

## Where the approach stops working

- **Many independent consumers.** Several teams maintaining their own snapshots can drift apart. A provider can publish a versioned OpenAPI artifact for multiple languages, or a shared client package when .NET consumers need the same implementation and policy.
- **Changing contracts.** Comparing old and new schemas helps catch removed operations and changed types. HTTP tests catch differences in serialization, routing and error handling. The [integration tests](../tests/IntegrationTests/) compare the provider's OpenAPI document with each client snapshot and send requests through the gateway. The [walkthrough](walkthrough.md) exercises the same routes on local ports.
- **Write operations.** Retrying a failed read and retrying an order creation have different consequences. A lost response can hide a successful write. The [orders client](../src/ApiGateway/OrdersClientRegistration.cs) keeps the standard resilience handler and disables retries for unsafe methods. A [test handler](../tests/UnitTests/ApiGateway.UnitTests/OrdersClientRetryTests.cs) returns 503 on the first attempt and counts calls. Only GET makes a second attempt. Preventing duplicates across separate client requests would also require deduplication.

The experiment keeps storage in memory and leaves service authentication out of scope. Its purpose is to make the cost of each integration choice visible in a small, runnable system.
