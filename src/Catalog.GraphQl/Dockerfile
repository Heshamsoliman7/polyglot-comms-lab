# Build context is the repo root, e.g.: docker build -f src/Catalog.GraphQl/Dockerfile -t catalog-graphql .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Shared.Contracts/Shared.Contracts.csproj src/Shared.Contracts/
COPY src/Catalog.GraphQl/Catalog.GraphQl.csproj src/Catalog.GraphQl/
RUN dotnet restore src/Catalog.GraphQl/Catalog.GraphQl.csproj

COPY src/Shared.Contracts/ src/Shared.Contracts/
COPY src/Catalog.GraphQl/ src/Catalog.GraphQl/
RUN dotnet publish src/Catalog.GraphQl/Catalog.GraphQl.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Catalog.GraphQl.dll"]
