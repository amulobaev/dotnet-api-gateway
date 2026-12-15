FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

FROM build AS orders-build
COPY src/OrdersApi/ OrdersApi/
RUN --mount=type=cache,id=dotnet-api-gateway-OrdersApi,target=/root/.nuget/packages,sharing=locked \
    dotnet publish OrdersApi/OrdersApi.csproj -c Release -o /out --no-self-contained

FROM build AS products-build
COPY src/ProductsApi/ ProductsApi/
RUN --mount=type=cache,id=dotnet-api-gateway-ProductsApi,target=/root/.nuget/packages,sharing=locked \
    dotnet publish ProductsApi/ProductsApi.csproj -c Release -o /out --no-self-contained

FROM build AS gateway-build
COPY src/OrdersApi.Client.Generated/ OrdersApi.Client.Generated/
COPY src/ApiGateway/ ApiGateway/
RUN --mount=type=cache,id=dotnet-api-gateway-ApiGateway,target=/root/.nuget/packages,sharing=locked \
    dotnet publish ApiGateway/ApiGateway.csproj -c Release -o /out --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
USER $APP_UID
EXPOSE 8080

FROM runtime AS orders
COPY --from=orders-build /out/ .
ENTRYPOINT ["dotnet", "OrdersApi.dll"]

FROM runtime AS products
COPY --from=products-build /out/ .
ENTRYPOINT ["dotnet", "ProductsApi.dll"]

FROM runtime AS gateway
COPY --from=gateway-build /out/ .
ENTRYPOINT ["dotnet", "ApiGateway.dll"]
