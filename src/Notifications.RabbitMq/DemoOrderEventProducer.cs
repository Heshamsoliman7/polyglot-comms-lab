using Notifications.RabbitMq.Messaging;
using Shared.Contracts;

namespace Notifications.RabbitMq;

/// <summary>
/// Simulates an application service producing order-status transitions and
/// writing them to the outbox, so the sample demonstrates the full
/// outbox -> publisher -> broker -> consumer -> DLQ/retry loop without
/// requiring a separate producer process.
/// </summary>
public class DemoOrderEventProducer(IOutboxStore outbox, ILogger<DemoOrderEventProducer> logger) : BackgroundService
{
    private static readonly OrderStatus[] Transitions = [OrderStatus.Confirmed, OrderStatus.Shipped];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var orderId = Guid.NewGuid();
            var newStatus = Transitions[Random.Shared.Next(Transitions.Length)];
            var changeEvent = OrderStatusChanged.Create(orderId, OrderStatus.Pending, newStatus);

            outbox.Enqueue(new OutboxMessage(Guid.NewGuid(), $"order.status.{newStatus.ToString().ToLowerInvariant()}", changeEvent));
            logger.LogInformation("Enqueued demo order event for order {OrderId}", orderId);

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
