using System.Collections.Concurrent;
using Shared.Contracts;

namespace Notifications.RabbitMq.Messaging;

public record OutboxMessage(Guid Id, string RoutingKey, OrderStatusChanged Payload, int Attempts = 0);

/// <summary>
/// Stand-in for a durable outbox table (e.g. an "Outbox" SQL table written
/// in the same DB transaction as the business change). Guarantees
/// at-least-once delivery: the business change and the "must publish this
/// event" intent are committed atomically, so a crash between "saved to DB"
/// and "published to RabbitMQ" can never lose the event - a background
/// dispatcher simply retries until the broker acknowledges it.
/// </summary>
public interface IOutboxStore
{
    void Enqueue(OutboxMessage message);
    bool TryDequeue(out OutboxMessage message);
    void Requeue(OutboxMessage message);
}

public class InMemoryOutboxStore : IOutboxStore
{
    private readonly ConcurrentQueue<OutboxMessage> _queue = new();

    public void Enqueue(OutboxMessage message) => _queue.Enqueue(message);

    public bool TryDequeue(out OutboxMessage message) => _queue.TryDequeue(out message!);

    public void Requeue(OutboxMessage message) => _queue.Enqueue(message);
}
