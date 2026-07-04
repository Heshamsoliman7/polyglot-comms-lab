using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;

namespace Notifications.RabbitMq.Messaging;

/// <summary>
/// Drains the outbox and publishes each message to the topic exchange with
/// publisher confirms enabled, so "published" means the broker has
/// persisted the message - not just that it left the socket. Transient
/// broker/network failures are retried with Polly's exponential backoff
/// before the message is put back on the outbox for a later pass.
/// </summary>
public class OutboxPublisherService(
    IOutboxStore outbox,
    RabbitMqConnectionManager connectionManager,
    IOptions<RabbitMqOptions> options,
    ILogger<OutboxPublisherService> logger) : BackgroundService
{
    private readonly RabbitMqOptions _options = options.Value;

    private static readonly ResiliencePipeline RetryPipeline = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            Delay = TimeSpan.FromMilliseconds(200)
        })
        .Build();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await connectionManager.GetConnectionAsync(stoppingToken);
        using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (!outbox.TryDequeue(out var message))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), stoppingToken);
                continue;
            }

            try
            {
                await RetryPipeline.ExecuteAsync(async ct =>
                {
                    var body = JsonSerializer.SerializeToUtf8Bytes(message.Payload);
                    var properties = new BasicProperties
                    {
                        Persistent = true,
                        ContentType = "application/json",
                        MessageId = message.Id.ToString(),
                        Headers = new Dictionary<string, object?> { ["x-retry-count"] = 0 }
                    };

                    await channel.BasicPublishAsync(
                        exchange: _options.Exchange,
                        routingKey: message.RoutingKey,
                        mandatory: true,
                        basicProperties: properties,
                        body: body,
                        cancellationToken: ct);
                }, stoppingToken);

                logger.LogInformation("Published order event {OrderId} ({RoutingKey})", message.Payload.OrderId, message.RoutingKey);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish outbox message {MessageId} after retries, re-queueing", message.Id);
                outbox.Requeue(message with { Attempts = message.Attempts + 1 });
            }
        }
    }
}
