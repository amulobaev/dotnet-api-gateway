# dotnet-api-gateway

Use English for documentation, code comments, API descriptions, sample data and commit messages. Keep agent instructions concise.
`CLAUDE.md` imports this file. Keep shared rules here.

## Architecture

- Target `net8.0`. Providers expose OpenAPI. Consumers track `swagger.json` in Git and build clients locally. Skip client NuGet publishing.
- ApiGateway owns the public `/api/orders` contract via `OrdersController`. Check it separately when changing OrdersApi.
- YARP forwards `/api/products` and `/api/categories` unchanged. Routes and service URLs live in `src/ApiGateway/appsettings.json`.

## Updating OrdersApi clients

1. Run OrdersApi in Development (see README). Fetch `http://localhost:5041/swagger/v1/swagger.json`.
   Review operations, DTOs and enums. Controller action names determine `operationId` and generated method names.
2. Keep identical snapshots in both `src/OrdersApi.Client.*` projects. Align Refitter settings beside each project file.
   Preserve `OrdersApi.Client.IOrdersApi`. Reference `Microsoft.AspNetCore.App`, import `Microsoft.AspNetCore.Mvc`
   and exclude `ProblemDetails` and `ValidationProblemDetails` to reuse the framework types.
3. Regenerate clients. Never edit generated code by hand.

| Project suffix | Settings | Check |
|---|---|---|
| Generated (default) | `.refitter` | MSBuild writes `obj/refitter/Output.cs` before compilation. Keep `obj/` untracked. |
| Cli | `.refitter` | Match CLI and Refitter.MSBuild versions. Run `.\src\OrdersApi.Client.Cli\generate.ps1` from the root. Track `Generated/Output.cs` with the schema. |

Keep exactly one client `ProjectReference` in `src/ApiGateway/ApiGateway.csproj`. When switching clients, retain
`AddRefitGeneratedClient<IOrdersApi>()`, `Services:Orders:BaseUrl` and `AddStandardResilienceHandler` with retries disabled for unsafe methods.

## Verification

Run from the repository root with the .NET 8 SDK.

```powershell
dotnet build dotnet-api-gateway.sln -c Release
dotnet test dotnet-api-gateway.sln -c Release --no-build
```

After changing client generation, run the integration tests with each client and restore the default reference.

Use xUnit and Moq's `Mock<IOrdersApi>` for gateway controller unit tests.
Run `tests/IntegrationTests` for the HTTP paths through Refit and YARP. Keep provider data isolated
per test. The OpenAPI checks compare the running OrdersApi document with both snapshots.
After DI or generator changes, run OrdersApi and ApiGateway per README. Compare
`Invoke-RestMethod 'http://localhost:5062/api/orders?status=Pending'` with the same request on port 5041
to verify client resolution and query forwarding.
