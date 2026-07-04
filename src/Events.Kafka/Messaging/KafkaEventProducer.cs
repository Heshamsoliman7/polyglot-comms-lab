using Confluent.Kafka;
using Microsoft.Extensions.Options;
using Shared.Contracts;
using System.Text.Json;

namespace Events.Kafka.Messaging;

/// <summary>
/// Produces order events keyed by OrderId so Kafka's partitioner routes all
/// events for the same order to the same partition - preserving per-order
/// ordering, which is the whole point of choosing a log over a plain queue.
/// EnableIdempotence + Acks.All + bounded MessageSendMaxRetries give
/// exactly-once-per-partition delivery semantics for producer retries.
/// </summary>
public class KafkaEventProducer : IAsyncDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaEventProducer> _logger;

    public KafkaEventProducer(IOptions<KafkaOptions> options, ILogger<KafkaEventProducer> logger)
    {
        _options = options.Value;
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            EnableIdempotence = true,
            Acks = Acks.All,
            MessageSendMaxRetries = 5,
            RetryBackoffMs = 200,
            LingerMs = 5,
            CompressionType = CompressionType.Snappy
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, error) => _logger.LogError("Kafka producer error: {Reason}", error.Reason))
            .Build();
    }

    public async Task PublishAsync(OrderStatusChanged @event, CancellationToken cancellationToken)
    {
        var message = new Message<string, string>
        {
            Key = @event.OrderId.ToString(),
            Value = JsonSerializer.Serialize(@event),
            Headers = new Headers { { "event-type", "OrderStatusChanged"u8.ToArray() } }
        };

        var result = await _producer.ProduceAsync(_options.Topic, message, cancellationToken);
        _logger.LogInformation("Produced event for order {OrderId} to {Topic}[{Partition}]@{Offset}",
            @event.OrderId, result.Topic, result.Partition.Value, result.Offset.Value);
    }

    public ValueTask DisposeAsync()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
        return ValueTask.CompletedTask;
    }
}
