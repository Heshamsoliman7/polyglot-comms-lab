using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Notifications.RabbitMq.Messaging;

/// <summary>
/// Declares the full topology (exchanges, queues, bindings, DLX and retry
/// queue) once at startup, before any publisher or consumer runs. Keeping
/// topology declaration idempotent and centralized avoids "queue not found"
/// races between the producer and consumer processes.
/// </summary>
public class RabbitMqTopologyInitializer(RabbitMqConnectionManager connectionManager, IOptions<RabbitMqOptions> options, ILogger<RabbitMqTopologyInitializer> logger) : IHostedService
{
    private readonly RabbitMqOptions _options = options.Value;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionManager.GetConnectionAsync(cancellationToken);
        using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // Dead-letter exchange + queue: messages that exceed max delivery
        // attempts land here permanently for manual inspection/replay -
        // never silently dropped.
        await channel.ExchangeDeclareAsync(_options.DeadLetterExchange, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_options.DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(_options.DeadLetterQueue, _options.DeadLetterExchange, routingKey: string.Empty, cancellationToken: cancellationToken);

        // Retry exchange + queue: a TTL queue with no consumers. Messages
        // expire after RetryDelayMilliseconds and are dead-lettered back
        // onto the main exchange for reprocessing - a delayed-retry pattern
        // that doesn't require a scheduler or polling.
        await channel.ExchangeDeclareAsync(_options.RetryExchange, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_options.RetryQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-message-ttl"] = _options.RetryDelayMilliseconds,
                ["x-dead-letter-exchange"] = _options.Exchange,
                ["x-dead-letter-routing-key"] = "order.status.retry"
            },
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(_options.RetryQueue, _options.RetryExchange, routingKey: string.Empty, cancellationToken: cancellationToken);

        // Main topic exchange + queue: routes order status events by
        // routing key (e.g. order.status.confirmed) and dead-letters failed
        // messages after they're nacked without requeue.
        await channel.ExchangeDeclareAsync(_options.Exchange, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_options.Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = _options.DeadLetterExchange
            },
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(_options.Queue, _options.Exchange, _options.RoutingKeyPattern, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(_options.Queue, _options.Exchange, "order.status.retry", cancellationToken: cancellationToken);

        logger.LogInformation("RabbitMQ topology declared: exchange={Exchange}, queue={Queue}, dlq={Dlq}, retry={Retry}",
            _options.Exchange, _options.Queue, _options.DeadLetterQueue, _options.RetryQueue);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
