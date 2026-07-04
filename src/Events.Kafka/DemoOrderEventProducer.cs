using Events.Kafka.Messaging;
using Shared.Contracts;

namespace Events.Kafka;

/// <summary>
/// Periodically produces sample order-status events so the sample
/// demonstrates the full producer -> topic -> consumer-group loop without
/// requiring an external event source.
/// </summary>
public class DemoOrderEventProducer(KafkaEventProducer producer, ILogger<DemoOrderEventProducer> logger) : BackgroundService
{
    private static readonly OrderStatus[] Transitions = [OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Cancelled];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var orderId = Guid.NewGuid();
            var newStatus = Transitions[Random.Shared.Next(Transitions.Length)];
            var changeEvent = OrderStatusChanged.Create(orderId, OrderStatus.Pending, newStatus);

            try
            {
                await producer.PublishAsync(changeEvent, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish demo Kafka event");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
