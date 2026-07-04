# Build context is the repo root, e.g.: docker build -f src/Notifications.RabbitMq/Dockerfile -t notifications-rabbitmq .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Shared.Contracts/Shared.Contracts.csproj src/Shared.Contracts/
COPY src/Notifications.RabbitMq/Notifications.RabbitMq.csproj src/Notifications.RabbitMq/
RUN dotnet restore src/Notifications.RabbitMq/Notifications.RabbitMq.csproj

COPY src/Shared.Contracts/ src/Shared.Contracts/
COPY src/Notifications.RabbitMq/ src/Notifications.RabbitMq/
RUN dotnet publish src/Notifications.RabbitMq/Notifications.RabbitMq.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Notifications.RabbitMq.dll"]
