namespace Shared.Contracts;

/// <summary>
/// Canonical order representation shared across the REST, gRPC, GraphQL,
/// RabbitMQ and Kafka services so every protocol talks about the same shape.
/// </summary>
public record Order(Guid Id, string ProductSku, int Quantity, decimal UnitPrice, OrderStatus Status, DateTimeOffset CreatedAt)
{
    public decimal Total => Quantity * UnitPrice;
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Shipped,
    Cancelled
}

/// <summary>
/// Integration event published whenever an order changes state.
/// Used as the payload for both the RabbitMQ (task/routing) and
/// Kafka (event log/streaming) demonstrations.
/// </summary>
public record OrderStatusChanged(Guid OrderId, OrderStatus PreviousStatus, OrderStatus NewStatus, DateTimeOffset OccurredAt)
{
    public static OrderStatusChanged Create(Guid orderId, OrderStatus previous, OrderStatus next) =>
        new(orderId, previous, next, DateTimeOffset.UtcNow);
}
