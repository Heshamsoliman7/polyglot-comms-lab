using Notifications.RabbitMq.Messaging;
using Shared.Contracts;
using Xunit;

namespace Notifications.RabbitMq.Tests;

public class InMemoryOutboxStoreTests
{
    [Fact]
    public void TryDequeue_OnEmptyStore_ReturnsFalse()
    {
        var store = new InMemoryOutboxStore();

        var result = store.TryDequeue(out var message);

        Assert.False(result);
        Assert.Null(message);
    }

    [Fact]
    public void Enqueue_ThenDequeue_ReturnsMessageInFifoOrder()
    {
        var store = new InMemoryOutboxStore();
        var first = CreateMessage("order.status.confirmed");
        var second = CreateMessage("order.status.shipped");

        store.Enqueue(first);
        store.Enqueue(second);

        store.TryDequeue(out var dequeuedFirst);
        store.TryDequeue(out var dequeuedSecond);

        Assert.Equal(first.Id, dequeuedFirst!.Id);
        Assert.Equal(second.Id, dequeuedSecond!.Id);
    }

    [Fact]
    public void Requeue_PutsMessageBackWithIncrementedAttempts()
    {
        var store = new InMemoryOutboxStore();
        var message = CreateMessage("order.status.confirmed");
        store.Enqueue(message);
        store.TryDequeue(out var dequeued);

        store.Requeue(dequeued! with { Attempts = dequeued.Attempts + 1 });
        store.TryDequeue(out var requeued);

        Assert.Equal(1, requeued!.Attempts);
    }

    private static OutboxMessage CreateMessage(string routingKey) =>
        new(Guid.NewGuid(), routingKey, OrderStatusChanged.Create(Guid.NewGuid(), OrderStatus.Pending, OrderStatus.Confirmed));
}
