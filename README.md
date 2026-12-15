# .NET API Gateway with Refit and YARP

This .NET 8 sample sends order requests through a typed Refit client and forwards catalog requests through YARP. Both paths share one ASP.NET Core gateway.

In a package-based workflow, even a new filter can require a client release before the consuming application can use it. This example lets the consumer review an OpenAPI snapshot and build its client locally. It also explores when a gateway can skip the client entirely.

[Design decisions](docs/README.md) · [HTTP walkthrough](docs/walkthrough.md) · [Client generation guide](docs/client-generation.md)

## Two paths through the gateway

```mermaid
flowchart LR
    Caller["HTTP caller"]
    subgraph Gateway["ApiGateway · 5062"]
        Controller["OrdersController"] --> Client["IOrdersApi · Refit"]
        Proxy["YARP"]
    end
    Caller -->|"/api/orders"| Controller
    Caller -->|"/api/products<br/>/api/categories"| Proxy
    Client --> Orders["OrdersApi · 5041"]
    Proxy --> Products["ProductsApi · 5250"]
```

**Orders.** The [gateway controller](src/ApiGateway/Controllers/OrdersController.cs) calls the generated client. It builds the public `Location` header for a new order and maps a rejected cancellation to HTTP 409. It still shares DTOs with the generated client, so changes to those types can affect callers.

**Products and categories.** [YARP routes](src/ApiGateway/appsettings.json) forward the path and query string to ProductsApi. The provider handles filtering and serialization. Adding a filter such as `inStock` requires no gateway action or product DTO.

## Run locally

Use the .NET 8 SDK for the default example. The services start with sample data in memory. Restarting a service resets its data.

From the repository root, run **one command per terminal**. Each command builds its project and starts the HTTP launch profile.

```sh
dotnet run --project src/OrdersApi --launch-profile http
dotnet run --project src/ProductsApi --launch-profile http
dotnet run --project src/ApiGateway --launch-profile http
```

Once all three services are listening, open the links below in a browser. Each pair should return the same data on a fresh start.

| Request | Through the gateway | Directly from the provider | Expected result |
| --- | --- | --- | --- |
| Pending orders | [Gateway](http://localhost:5062/api/orders?status=Pending) | [OrdersApi](http://localhost:5041/api/orders?status=Pending) | One order with a total of `2298.98` |
| Products in stock | [Gateway](http://localhost:5062/api/products?inStock=true) | [ProductsApi](http://localhost:5250/api/products?inStock=true) | Four products |
| Categories | [Gateway](http://localhost:5062/api/categories) | [ProductsApi](http://localhost:5250/api/categories) | Two categories |

Explore the endpoints in Swagger UI for [OrdersApi](http://localhost:5041/swagger), [ProductsApi](http://localhost:5250/swagger) and [ApiGateway](http://localhost:5062/swagger). The gateway lists its controller actions. The proxied routes appear in the ProductsApi document.

Press `Ctrl+C` in each terminal to stop the services.

## Compare three ways to generate the same client

Refitter reads the [OrdersApi schema](src/OrdersApi.Client.Generated/swagger.json) and generates the `IOrdersApi` interface and DTOs. Refit generates the HTTP implementation. All three projects use the same [gateway registration](src/ApiGateway/Program.cs).

| Client project | When generation runs | What goes into Git |
| --- | --- | --- |
| [MSBuild](src/OrdersApi.Client.Generated/) **(default)** | Before compilation | Schema and settings |
| [CLI](src/OrdersApi.Client.Cli/) | When a developer runs the generation script | Schema, settings and generated C# |
| [Source generator](src/OrdersApi.Client.SourceGenerator/) | Inside the compiler | Schema and settings |

To compare them, [switch one project reference](docs/client-generation.md#compare-clients) and repeat the pending order request. The client builds from a local file, so a successful build alone cannot detect changes to the running provider.

## Build and test the full solution

The full solution was verified with **SDK 11.0.101 and the ASP.NET Core 8 runtime**. SDK 8.0.420 cannot load the `.slnx` file or initialize the optional source generator. With that SDK, use the [individual project commands](docs/client-generation.md#sdk-and-runtime).

```sh
dotnet build dotnet-api-example.slnx -c Release
dotnet test dotnet-api-example.slnx -c Release --no-build
```

The [xUnit tests](tests/UnitTests/) cover order state transitions, repository queries and gateway response handling. The [HTTP walkthrough](docs/walkthrough.md) checks client registration, query forwarding and error responses across service boundaries.

## Limits of the example

- All services run locally without authentication or persistent storage.
- The default resilience policy can retry order creation after a transient failure. The sample has no duplicate protection.
- An empty order currently returns HTTP 400 from OrdersApi and HTTP 500 through the gateway. The [error handling walkthrough](docs/walkthrough.md#check-how-errors-cross-the-boundary) reproduces the difference.
