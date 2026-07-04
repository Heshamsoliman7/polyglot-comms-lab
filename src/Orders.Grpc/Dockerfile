# Build context is the repo root, e.g.: docker build -f src/Orders.Grpc/Dockerfile -t orders-grpc .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Shared.Contracts/Shared.Contracts.csproj src/Shared.Contracts/
COPY src/Orders.Grpc/Orders.Grpc.csproj src/Orders.Grpc/
RUN dotnet restore src/Orders.Grpc/Orders.Grpc.csproj

COPY src/Shared.Contracts/ src/Shared.Contracts/
COPY src/Orders.Grpc/ src/Orders.Grpc/
RUN dotnet publish src/Orders.Grpc/Orders.Grpc.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Orders.Grpc.dll"]
