# .NET API Gateway with Refit and YARP

[![CI](https://github.com/amulobaev/dotnet-api-gateway/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/amulobaev/dotnet-api-gateway/actions/workflows/ci.yml)

This .NET 8 sample sends order requests through a typed Refit client and forwards catalog requests through YARP. Both paths share one ASP.NET Core gateway.

In a package-based workflow, even a new filter can require a client release before the consuming application can use it. This example lets the consumer review an OpenAPI snapshot and build its client locally. It also explores when a gateway can skip the client entirely.

[Design decisions](docs/README.md) · [HTTP walkthrough](docs/walkthrough.md) · [Client generation guide](docs/client-generation.md)

## Quick start with Docker Compose

From the repository root, start the [three services](docker-compose.yml) with Docker Compose and Linux containers. The build uses the .NET 8 SDK inside Docker.

```sh
docker compose up --build
```

Open [pending orders](http://localhost:5062/api/orders?status=Pending) to see one order totaling `2298.98`. Then try [products in stock](http://localhost:5062/api/products?inStock=true) to see four products. The first request uses Refit and the second uses YARP.

Compose binds ports `5041`, `5250` and `5062` to the loopback interface and enables Swagger UI for local development. The gateway waits for both providers to respond. Run `docker compose ps` in another terminal to check that all three services are healthy.

Press `Ctrl+C` to stop the services and run `docker compose down` to remove the containers and network. Restarting a provider resets its sample data.

[Run with the .NET SDK](#run-with-the-net-sdk) · [Compare responses](#compare-responses) · [Trace requests and errors](docs/walkthrough.md)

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

## Run with the .NET SDK

Use the .NET 8 SDK for the default example. Stop the Compose stack first if it is running. Both options use the same local ports and in-memory sample data.

From the repository root, run **one command per terminal**. Each command builds its project and starts the HTTP launch profile.

```sh
dotnet run --project src/OrdersApi --launch-profile http
dotnet run --project src/ProductsApi --launch-profile http
dotnet run --project src/ApiGateway --launch-profile http
```

Press `Ctrl+C` in each terminal to stop the services.

## Compare responses

With either setup running, open the links below in a browser. Each pair should return the same data on a fresh start.

| Request | Through the gateway | Directly from the provider | Expected result |
| --- | --- | --- | --- |
| Pending orders | [Gateway](http://localhost:5062/api/orders?status=Pending) | [OrdersApi](http://localhost:5041/api/orders?status=Pending) | One order with a total of `2298.98` |
| Products in stock | [Gateway](http://localhost:5062/api/products?inStock=true) | [ProductsApi](http://localhost:5250/api/products?inStock=true) | Four products |
| Categories | [Gateway](http://localhost:5062/api/categories) | [ProductsApi](http://localhost:5250/api/categories) | Two categories |

Explore the endpoints in Swagger UI for [OrdersApi](http://localhost:5041/swagger), [ProductsApi](http://localhost:5250/swagger) and [ApiGateway](http://localhost:5062/swagger). The gateway lists its controller actions. The proxied routes appear in the ProductsApi document.

## Compare MSBuild and CLI generation

Refitter reads the [OrdersApi schema](src/OrdersApi.Client.Generated/swagger.json) and generates the `IOrdersApi` interface and DTOs. Refit generates the HTTP implementation. Both clients use the same [gateway registration](src/ApiGateway/OrdersClientRegistration.cs).

| Client project | When generation runs | What goes into Git |
| --- | --- | --- |
| [MSBuild](src/OrdersApi.Client.Generated/) **(default)** | Before compilation | Schema and settings |
| [CLI](src/OrdersApi.Client.Cli/) | When a developer runs the generation script | Schema, settings and generated C# |

To compare them, [switch one project reference](docs/client-generation.md#compare-clients) and repeat the pending order request. The client builds from a local file, so a successful build alone cannot detect changes to the running provider.

## Build and test the full solution

Use the .NET 8 SDK. The [CI workflow](.github/workflows/ci.yml) builds the solution and runs the tests with the default client. A separate job starts Docker Compose and checks the order, product and category responses through the gateway.

```sh
dotnet build dotnet-api-gateway.sln -c Release
dotnet test dotnet-api-gateway.sln -c Release --no-build
```

The [unit tests](tests/UnitTests/) cover order transitions, product search, stock updates, validation, gateway errors and HTTP retries.

The [integration tests](tests/IntegrationTests/) run the three applications in memory with xUnit and `WebApplicationFactory`. Requests pass through the generated Refit client or the configured YARP routes. Each test starts with fresh data. You can run the suite without Docker, listening ports or a separate server process.

```sh
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release
```

The [OpenAPI tests](tests/IntegrationTests/OpenApiTests.cs) compare the live OrdersApi document with both client snapshots. If a snapshot differs, [review the contract change](docs/client-generation.md#review-a-contract-change) before regenerating clients. To try the same routes over local sockets, follow the [HTTP walkthrough](docs/walkthrough.md).

## Error responses

The APIs use `application/problem+json`. A `ProblemDetails` response describes the failure with an HTTP status and a title. For invalid input, `ValidationProblemDetails` adds an `errors` map keyed by field name. [Try the error examples](docs/walkthrough.md#check-how-errors-cross-the-boundary) to see how the gateway handles validation, conflicts and unavailable services.

## Limits of the example

- All services run locally without authentication or persistent storage.
- The gateway retries transient failures on order reads. It sends POST, PUT and DELETE requests once. A caller that resubmits a POST can still create duplicate orders.
- The sample does not check whether ordered products exist in the catalog.
