# Trace a request through the gateway

[Why this example exists](README.md) · [Client generation](client-generation.md)

Start with a fresh process for each service. Orders and products use independent in-memory data sets. Restarting a service restores its sample data. Run the commands below from the repository root in PowerShell 7 or later.

## Build and run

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

| Service | Local URL | What to look for |
| --- | --- | --- |
| OrdersApi | [Swagger on 5041](http://localhost:5041/swagger) | Five operations on orders |
| ProductsApi | [Swagger on 5250](http://localhost:5250/swagger) | Product and category endpoints |
| ApiGateway | [Swagger on 5062](http://localhost:5062/swagger) | The public orders controller. YARP routes work even though they are absent from this document. |

## Check the generated client

Run this in a fourth terminal. The filter matters because the provider starts with four orders and only one is pending.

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

The third seeded order has already shipped. Try cancelling it through the gateway.

```powershell
curl.exe -i -X DELETE http://localhost:5062/api/orders/aaaaaaaa-0000-0000-0000-000000000003
```

On Linux or macOS, use `curl` in place of `curl.exe`. Expect HTTP 409. The provider rejects the transition and the gateway maps the Refit exception to a conflict response.

A second example exposes a gap in the current implementation. Use the same terminal for both requests.

```powershell
$body = '{"customerId":"11111111-0000-0000-0000-000000000001","lines":[]}'
foreach ($base in $provider, $gateway) {
    $response = Invoke-WebRequest -Method Post -Uri "$base/api/orders" -Body $body -ContentType 'application/json' -SkipHttpErrorCheck
    "$base returned $($response.StatusCode)"
}
```

OrdersApi returns 400 for an empty list. The gateway currently returns 500 because its create action leaves the downstream validation exception unhandled. This is a useful regression case for a future integration test. The public API should report a client input error without exposing internal exception details.

Press `Ctrl+C` in each service terminal when finished.
