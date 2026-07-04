# Build context is the repo root, e.g.: docker build -f src/Gateway.Http/Dockerfile -t gateway-http .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Shared.Contracts/Shared.Contracts.csproj src/Shared.Contracts/
COPY src/Gateway.Http/Gateway.Http.csproj src/Gateway.Http/
RUN dotnet restore src/Gateway.Http/Gateway.Http.csproj

COPY src/Shared.Contracts/ src/Shared.Contracts/
COPY src/Gateway.Http/ src/Gateway.Http/
RUN dotnet publish src/Gateway.Http/Gateway.Http.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Gateway.Http.dll"]
