# Build context is the repo root, e.g.: docker build -f src/Events.Kafka/Dockerfile -t events-kafka .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Shared.Contracts/Shared.Contracts.csproj src/Shared.Contracts/
COPY src/Events.Kafka/Events.Kafka.csproj src/Events.Kafka/
RUN dotnet restore src/Events.Kafka/Events.Kafka.csproj

COPY src/Shared.Contracts/ src/Shared.Contracts/
COPY src/Events.Kafka/ src/Events.Kafka/
RUN dotnet publish src/Events.Kafka/Events.Kafka.csproj -c Release -o /app --no-restore

# librdkafka (native dependency of Confluent.Kafka) requires the full
# runtime image rather than -alpine, which lacks the glibc it links against.
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Events.Kafka.dll"]
