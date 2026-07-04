using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts;

namespace Notifications.RabbitMq.Messaging;

/// <summary>
/// Consumes order events with manual acknowledgement and a bounded retry
/// policy: transient failures increment a header counter and route the
/// message through a TTL "retry" queue for delayed reprocessing; once
/// MaxDeliveryAttempts is exceeded the message is nacked without requeue,
/// which the queue's dead-letter-exchange sends straight to the DLQ.
/// </summary>
public class NotificationsConsumerService(
    RabbitMqConnectionManager connectionManager,
    IOptions<RabbitMqOptions> options,
    ILogger<NotificationsConsumerService> logger) : BackgroundService
{
    private readonly RabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await connectionManager.GetConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Process at most one unacknowledged message at a time per
        // consumer - a simple but effective way to avoid overwhelming a
        // slow downstream dependency (e.g. an email/SMS provider).
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var attempts = GetRetryCount(ea.BasicProperties.Headers);
            try
            {
                var payload = JsonSerializer.Deserialize<OrderStatusChanged>(ea.Body.Span)
                    ?? throw new InvalidOperationException("Empty payload");

                await ProcessNotificationAsync(payload, stoppingToken);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception ex)
            {
                if (attempts + 1 >= _options.MaxDeliveryAttempts)
                {
                    logger.LogError(ex, "Message exceeded {MaxAttempts} attempts, routing to DLQ", _options.MaxDeliveryAttempts);
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                }
                else
                {
                    logger.LogWarning(ex, "Processing failed (attempt {Attempt}), routing to retry queue", attempts + 1);
                    await RepublishWithRetryAsync(channel, ea, attempts + 1, stoppingToken);
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
                }
            }
        };

        await channel.BasicConsumeAsync(_options.Queue, autoAck: false, consumer, stoppingToken);

        // Keep the background service alive for the app lifetime; the
        // consumer callback above does the actual work.
        await Task.Delay(Timeout.Infinite, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
    }

    private async Task ProcessNotificationAsync(OrderStatusChanged notification, CancellationToken cancellationToken)
    {
        // Placeholder for real work: send an email/push/SMS notification.
        // Simulated here so the sample runs without external providers.
        logger.LogInformation(
            "Notifying customer: order {OrderId} moved {Previous} -> {New}",
            notification.OrderId, notification.PreviousStatus, notification.NewStatus);
        await Task.CompletedTask;
    }

    private async Task RepublishWithRetryAsync(IChannel channel, BasicDeliverEventArgs ea, int attempt, CancellationToken cancellationToken)
    {
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType,
            MessageId = ea.BasicProperties.MessageId,
            Headers = new Dictionary<string, object?> { ["x-retry-count"] = attempt }
        };

        await channel.BasicPublishAsync(
            exchange: _options.RetryExchange,
            routingKey: string.Empty,
            mandatory: false,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: cancellationToken);
    }

    private static int GetRetryCount(IDictionary<string, object?>? headers)
    {
        if (headers is not null && headers.TryGetValue("x-retry-count", out var value))
        {
            return value switch
            {
                int i => i,
                long l => (int)l,
                byte[] bytes => int.Parse(Encoding.UTF8.GetString(bytes)),
                _ => 0
            };
        }

        return 0;
    }
}
