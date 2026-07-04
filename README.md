# Polyglot Comms Lab

A single solution that implements the **same order-management domain** five
times over — once per major inter-service communication pattern — to
demonstrate idiomatic, production-minded usage of each:

| Service | Protocol | Best practices demonstrated |
|---|---|---|
| `Gateway.Http` | REST / HTTP | API versioning, RFC 7807 problem details, health checks, rate limiting, idempotency keys, resilient `HttpClient` |
| `Orders.Grpc` | gRPC | Proto-first contracts, unary + server-streaming RPCs, logging interceptor, health checks, server reflection |
| `Catalog.GraphQl` | GraphQL | DataLoader batching (N+1 avoidance), cursor pagination/filtering/sorting, subscriptions over WebSockets, query-depth limiting |
| `Notifications.RabbitMq` | RabbitMQ (AMQP) | Topic exchange routing, outbox pattern, publisher confirms, retry queue (TTL + DLX), dead-letter queue |
| `Events.Kafka` | Kafka | Key-based partitioning for ordering, idempotent producer (`acks=all`), consumer groups, manual offset commit, DLQ topic for poison messages |

All services share one contract library, `Shared.Contracts`, so the same
`Order` / `OrderStatusChanged` shapes flow through every transport.

## Why five protocols?

| | Best for | Trade-off shown here |
|---|---|---|
| **REST/HTTP** | Public APIs, simple CRUD, broad client compatibility | Verb/URL semantics, no native streaming |
| **gRPC** | Internal service-to-service RPC, streaming, low latency | Requires HTTP/2 + codegen, less browser-friendly |
| **GraphQL** | Client-driven queries, aggregating multiple resources, real-time UI | N+1 risk (mitigated with DataLoader), query-cost control needed |
| **RabbitMQ** | Task queues, flexible routing topologies, request/reply over messaging | Broker-managed state, no replay of history |
| **Kafka** | High-throughput event streaming, replay, multi-consumer fan-out, event sourcing | Higher operational complexity, log-based (not routing-based) |

## Architecture

```mermaid
flowchart LR
    Client -->|REST| Gateway[Gateway.Http]
    Client -->|gRPC| Orders[Orders.Grpc]
    Client -->|GraphQL| Catalog[Catalog.GraphQl]

    Gateway -. resilient HttpClient .-> Orders

    Orders -->|order events| Outbox[(Outbox)]
    Catalog -->|order events| Outbox

    Outbox --> RabbitPublisher[Notifications.RabbitMq
    outbox publisher]
    RabbitPublisher --> RabbitExchange{{RabbitMQ
    topic exchange}}
    RabbitExchange --> RabbitConsumer[Notifications consumer]
    RabbitExchange -.retry/TTL.-> RetryQueue[(Retry queue)]
    RabbitExchange -.max attempts.-> DLQ1[(Dead-letter queue)]

    Producer2[Events.Kafka
    producer] --> KafkaTopic{{Kafka
    order-events topic}}
    KafkaTopic --> KafkaConsumer[Events.Kafka
    consumer group]
    KafkaConsumer -.poison message.-> DLQ2[(order-events.dlq)]
```

## Running locally

Requires Docker (with Compose) or the .NET 10 SDK.

### Everything, containerized

```bash
docker compose up --build
```

| Service | URL |
|---|---|
| Gateway.Http (Swagger/OpenAPI) | http://localhost:8081/openapi/v1.json |
| Gateway.Http health | http://localhost:8081/health |
| Orders.Grpc (reflection) | `grpcurl -plaintext localhost:8082 list` |
| Catalog.GraphQl (Banana Cake Pop IDE) | http://localhost:8083/graphql |
| RabbitMQ management UI | http://localhost:15672 (guest/guest) |

`notifications-rabbitmq` and `events-kafka` are headless workers - watch
their logs (`docker compose logs -f notifications-rabbitmq events-kafka`) to
see the outbox → broker → consumer → retry/DLQ loop in action.

### Just the .NET services (bring your own broker)

```bash
dotnet build
dotnet test
dotnet run --project src/Gateway.Http
dotnet run --project src/Orders.Grpc
dotnet run --project src/Catalog.GraphQl
```

`Notifications.RabbitMq` and `Events.Kafka` need a reachable RabbitMQ/Kafka
broker - point them at one via `appsettings.json` or environment variables
(`RabbitMq__HostName`, `Kafka__BootstrapServers`).

## Sample requests

**REST** - create an order (idempotent via header):
```bash
curl -X POST http://localhost:8081/api/v1/orders \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 11111111-1111-1111-1111-111111111111" \
  -d '{"productSku":"SKU-001","quantity":2,"unitPrice":89.99}'
```

**gRPC** - unary call with grpcurl:
```bash
grpcurl -plaintext -d '{"productSku":"SKU-001","quantity":1,"unitPrice":89.99}' \
  localhost:8082 orders.OrdersService/CreateOrder
```

**GraphQL** - paginated query:
```graphql
{
  products(first: 2) {
    nodes { sku name price }
    totalCount
  }
}
```

## Testing

Each service has a matching xUnit test project (unit tests for gRPC/outbox
logic, `WebApplicationFactory`-based integration tests for the HTTP and
GraphQL endpoints). Run the whole suite with:

```bash
dotnet test
```

## Repository layout

```
src/
  Shared.Contracts/       Cross-service DTOs (Order, Product, events)
  Gateway.Http/           REST API
  Orders.Grpc/            gRPC API
  Catalog.GraphQl/        GraphQL API
  Notifications.RabbitMq/ RabbitMQ producer/consumer worker
  Events.Kafka/           Kafka producer/consumer worker
tests/                    One xUnit project per service
docker-compose.yml        RabbitMQ + Kafka (KRaft) + all five services
.github/workflows/ci.yml  Build, test, and per-service Docker image build
```
