# Building a client from a reviewed OpenAPI document

[Why this example exists](README.md) · [Run the HTTP checks](walkthrough.md)

Both client projects consume the same OrdersApi schema and expose `OrdersApi.Client.IOrdersApi`. Refitter translates OpenAPI into a Refit interface and DTOs. Refit generates the implementation that sends HTTP requests. The experiment changes when generation happens and which artifacts a reviewer sees.

| Project | When generation runs | What a reviewer can inspect |
| --- | --- | --- |
| [Generated](../src/OrdersApi.Client.Generated/) (default) | Refitter.MSBuild runs before compilation. | The schema and [settings](../src/OrdersApi.Client.Generated/.refitter) are tracked. Inspect `obj/refitter/Output.cs` locally. |
| [Cli](../src/OrdersApi.Client.Cli/) | A developer runs the [script](../src/OrdersApi.Client.Cli/generate.ps1) after changing the schema. | Git shows the schema and the [generated C# diff](../src/OrdersApi.Client.Cli/Generated/Output.cs). A normal build compiles the existing file. |

## SDK and runtime

All projects target `net8.0`. Run `dotnet --version` to see which SDK your shell selects. CI builds the [solution](../dotnet-api-gateway.sln) inside the .NET 8 SDK image. Both clients use Refitter 2.4.5.

## Compare clients

1. Use the [SDK setup](walkthrough.md#start-with-the-net-sdk) for this comparison. The Docker image builds the default MSBuild client. Stop the gateway and keep OrdersApi running with the same data.
2. In [ApiGateway.csproj](../src/ApiGateway/ApiGateway.csproj), replace the existing client reference with exactly one of the following project paths. Multiple references would expose competing definitions of the same interface.
3. Run `dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release` to exercise the selected client. Restart the gateway and repeat the [filtered order request](walkthrough.md#check-the-generated-client). Restore the default reference after the comparison.

| Variant | ProjectReference Include |
| --- | --- |
| MSBuild | `../OrdersApi.Client.Generated/OrdersApi.Client.Generated.csproj` |
| CLI | `../OrdersApi.Client.Cli/OrdersApi.Client.Cli.csproj` |

```powershell
dotnet run --project src/ApiGateway -c Release --launch-profile http
```

Keep [the registration](../src/ApiGateway/OrdersClientRegistration.cs) unchanged. Both variants use `AddRefitGeneratedClient<IOrdersApi>()`, the `Services:Orders:BaseUrl` setting and the same resilience handler. Switching the registration or the endpoint at the same time would make it harder to isolate a generator difference.

## Check for contract drift

Run the contract tests from the repository root.

```sh
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release --filter FullyQualifiedName~OpenApiTests
```

The test project copies each client's `swagger.json` into its output directory under a separate name. The tests request the document from OrdersApi in memory and compare parsed JSON. Whitespace and object property order do not affect the result. Array order and changes to descriptions, operations or constraints do.

A failure identifies the client snapshot to inspect. This check detects a difference, including an additive change. Review the diff to determine whether consumers need code changes. A passing snapshot check alone cannot prove that the CLI output was regenerated. Run the HTTP tests with that client selected to exercise it.

## Review a contract change

Start OrdersApi with the `http` launch profile. Download the provider's document to a temporary file before touching the committed copies.

```powershell
$candidate = New-TemporaryFile
Invoke-WebRequest 'http://localhost:5041/swagger/v1/swagger.json' -OutFile $candidate.FullName
git diff --no-index --ignore-space-at-eol -- src/OrdersApi.Client.Generated/swagger.json $candidate.FullName
```

A diff exit code of 1 means the files differ. Check the following before accepting a new snapshot.

- **Operations.** [OrdersApi](../src/OrdersApi/Program.cs) derives `operationId` from the action name. Renaming a C# action can rename a generated client method even when its HTTP path stays fixed.
- **Parameters and DTOs.** Compare required fields, nullability, enum members and error responses. Check the public [gateway actions](../src/ApiGateway/Controllers/OrdersController.cs) separately because they reuse generated DTOs.
- **Document versions.** The `openapi` field identifies the document format. The provider supplies `info.version`. Inspect the actual operation and schema changes even if the version string stays the same.

After reviewing the diff, update both snapshots together. This repository duplicates the inputs to let each variant build independently. Keep the namespace and exclusions aligned across the settings files. The clients reuse the ASP.NET Core types `ProblemDetails` and `ValidationProblemDetails`.

```powershell
foreach ($variant in 'Generated', 'Cli') {
    Copy-Item -LiteralPath $candidate.FullName -Destination "src/OrdersApi.Client.$variant/swagger.json"
}
Get-FileHash -Path 'src/OrdersApi.Client.*/swagger.json' -Algorithm SHA256
```

The hashes should match. For the CLI variant, use the same Refitter version as the MSBuild project (2.4.5 in this example). With that CLI installed, run the following from the repository root with the .NET 8 SDK.

```powershell
.\src\OrdersApi.Client.Cli\generate.ps1
git diff -- src/OrdersApi.Client.Cli/Generated/Output.cs
dotnet build dotnet-api-gateway.sln -c Release
dotnet test dotnet-api-gateway.sln -c Release --no-build
```

Review the generated CLI file with the snapshots. Correct the schema or generator configuration if the output is wrong. Always regenerate the output from its inputs. Keep `obj/` out of Git. Finish with the [HTTP checks](walkthrough.md) against the updated provider.
