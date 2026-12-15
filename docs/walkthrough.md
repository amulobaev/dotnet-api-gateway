# Trace a request through the gateway

[Why this example exists](README.md) · [Client generation](client-generation.md)

Start with a fresh process for each service. Orders and products use independent in-memory data sets. Restarting a service restores its sample data. Run the commands below from the repository root in PowerShell 7 or later.

## Start with Docker Compose

```powershell
docker compose up --build --wait
docker compose ps
```

The `--wait` option starts the stack in the background and waits for all three health checks to pass. Continue with [the service URLs](#service-urls). If a check fails, inspect the output of `docker compose logs`.

Each container listens on port `8080`. Inside the gateway, Compose sets the Refit base URL to `http://orders:8080` and the YARP destination to `http://products:8080/`. On the host, use the same localhost URLs as in the SDK setup.

The provider checks read orders and categories. Once both providers are healthy, Compose starts the gateway. Its check reads the same two resources through Refit and YARP, so you will see periodic GET requests in the logs.

## Start with the .NET SDK

The projects target .NET 8. The full solution has been verified with SDK 11.0.101 and the .NET 8 ASP.NET Core runtime. With SDK 8.0.420, use the individual project commands in the [build guide](client-generation.md#sdk-and-runtime).

```powershell
dotnet build dotnet-api-gateway.slnx -c Release
dotnet test dotnet-api-gateway.slnx -c Release --no-build
```

Open three terminals. Run one command in each and wait for each service to start listening.

```powershell
dotnet run --project src/OrdersApi -c Release --no-build --launch-profile http
dotnet run --project src/ProductsApi -c Release --no-build --launch-profile http
dotnet run --project src/ApiGateway -c Release --no-build --launch-profile http
```

## Service URLs

| Service | Local URL | What to look for |
| --- | --- | --- |
| OrdersApi | [Swagger on 5041](http://localhost:5041/swagger) | Five operations on orders |
| ProductsApi | [Swagger on 5250](http://localhost:5250/swagger) | Product and category endpoints |
| ApiGateway | [Swagger on 5062](http://localhost:5062/swagger) | The public orders controller. YARP routes work even though they are absent from this document. |

## Check the generated client

Run this in a PowerShell terminal while all three services are running. The filter matters because the provider starts with four orders and only one is pending.

```powershell
$provider = 'http://localhost:5041'
$gateway = 'http://localhost:5062'
$path = '/api/orders?status=Pending'

$direct = Invoke-RestMethod "$provider$path"
$public = Invoke-RestMethod "$gateway$path"
$public | Select-Object id, status, total

if ($direct.Count -ne 1 -or $public.Count -ne 1 -or
    $public[0].id -ne $direct[0].id -or $public[0].status -ne 'Pending') {
    throw 'The gateway did not return the expected pending order.'
}
```

Expect order `aaaaaaaa-0000-0000-0000-000000000001`. This checks that the gateway can resolve the generated client, reach the provider, send the query parameter and deserialize a real response. A mock returning an already filtered collection skips all four steps.

## Check pass-through routing

```powershell
$catalog = 'http://localhost:5250'
foreach ($route in '/api/products?inStock=true', '/api/categories') {
    $direct = Invoke-RestMethod "$catalog$route"
    $public = Invoke-RestMethod "$gateway$route"
    if (($direct.id -join ',') -ne ($public.id -join ',')) {
        throw "Different results for $route"
    }
    "$route returned $($public.Count) items"
}
```

With the seed data, expect four products in stock and two categories. Here the provider performs the filtering. The gateway has no product DTOs to update when a new field appears.

## Check how errors cross the boundary

Inspect the HTTP status, the `Content-Type` header and the JSON body together. For these API errors the media type is `application/problem+json`. Use the HTTP status for program logic. Error messages are for people and can change.

| Status | Response type | Example |
| --- | --- | --- |
| 400 | `ValidationProblemDetails` | An order line has an invalid quantity. The `errors` map identifies the field. |
| 404 | `ProblemDetails` | No order exists with that ID, or the route does not exist. |
| 405 / 415 | `ProblemDetails` | The endpoint rejects the HTTP method or request media type. |
| 409 | `ProblemDetails` | An order has shipped and can no longer be cancelled. |
| 500 | `ProblemDetails` | A service encountered an unexpected exception. |
| 502 / 503 / 504 | `ProblemDetails` | The gateway could not reach a provider, its circuit breaker was open, or the request timed out. |

The third seeded order has already shipped. Try cancelling it through the gateway.

```powershell
curl.exe -i -X DELETE http://localhost:5062/api/orders/aaaaaaaa-0000-0000-0000-000000000003
```

On Linux or macOS, use `curl` in place of `curl.exe`. Expect HTTP 409. The provider rejects the transition. The gateway returns a public problem response with these fields. A request-specific trace ID may also be present.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "The order cannot be changed in its current state.",
  "status": 409
}
```

Next, submit an empty order to each endpoint. Use the same terminal so that `$provider` and `$gateway` still refer to the running services.

```powershell
$body = '{"customerId":"11111111-0000-0000-0000-000000000001","lines":[]}'
foreach ($base in $provider, $gateway) {
    $problem = Invoke-RestMethod -Method Post -Uri "$base/api/orders" -Body $body -ContentType 'application/json' `
        -SkipHttpErrorCheck -StatusCodeVariable status -ResponseHeadersVariable headers
    if ([string]$headers['Content-Type'] -notlike 'application/problem+json*') {
        throw "Expected a problem response from $base"
    }
    if ($status -ne 400 -or !$problem.errors.Lines) {
        throw "Expected a validation error for Lines from $base"
    }
    $problem.errors.Lines
}
```

Both endpoints return HTTP 400. Compare the field names in `errors`, since the exact messages can differ. The gateway validates the generated request model before forwarding. If OrdersApi rejects a line that passed those checks, the gateway returns the provider's field errors without copying its internal diagnostics.

| Input | Expected result |
| --- | --- |
| Empty order | HTTP 400 with `Lines` |
| Null first line | HTTP 400 with `Lines[0]` |
| Quantity below one | HTTP 400 with `Lines[0].Quantity` |
| Negative unit price | HTTP 400 with `Lines[0].UnitPrice` |
| One item with a zero price | HTTP 201 with a zero total |

The stock route uses YARP. ProductsApi accepts zero stock and rejects a negative quantity. The following check verifies that a rejected update leaves the original stock intact.

```powershell
$product = "$gateway/api/products/dddddddd-0000-0000-0000-000000000001"
$before = (Invoke-RestMethod $product).stockQuantity
$response = Invoke-WebRequest -Method Put -Uri "$product/stock" -ContentType 'application/json' -Body '{"quantity":-1}' -SkipHttpErrorCheck
$after = (Invoke-RestMethod $product).stockQuantity
if ($response.StatusCode -ne 400 -or $before -ne $after) {
    throw 'The service should reject negative stock without modifying the product.'
}
```

## Test a provider outage

With Compose, stop ProductsApi, inspect the gateway response and bring the provider back.

```powershell
docker compose stop products
try {
    $problem = Invoke-RestMethod "$gateway/api/products" -SkipHttpErrorCheck -StatusCodeVariable status
    $problem | ConvertTo-Json
    if ($status -ne 502 -or $problem.status -ne 502) {
        throw 'Expected a 502 problem response.'
    }
} finally {
    docker compose up --wait
}
```

With the SDK, press `Ctrl+C` in the ProductsApi terminal, run the same request and restart ProductsApi. Expect HTTP 502 and a problem response while the provider is offline. After it restarts, [check the catalog routes](#check-pass-through-routing) again.

## Clean up

Run `docker compose down` for the Compose setup. For the SDK setup, press `Ctrl+C` in each service terminal.
