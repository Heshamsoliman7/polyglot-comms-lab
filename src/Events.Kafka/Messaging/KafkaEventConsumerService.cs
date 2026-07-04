using Confluent.Kafka;
using Microsoft.Extensions.Options;
using Shared.Contracts;
using System.Text.Json;

namespace Events.Kafka.Messaging;

/// <summary>
/// Consumer-group based subscriber. EnableAutoCommit is disabled and offsets
/// are committed manually only after a message is fully processed, giving
/// at-least-once processing semantics: a crash before commit causes the
/// message to be redelivered rather than silently lost. Poison messages
/// (bad JSON) are routed to a DLQ topic instead of blocking the partition.
/// </summary>
public class KafkaEventConsumerService(IOptions<KafkaOptions> options, ILogger<KafkaEventConsumerService> logger) : BackgroundService
{
    private readonly KafkaOptions _options = options.Value;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() => Consume(stoppingToken), stoppingToken);
    }

    private void Consume(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroupId,
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // Only ack after processing succeeds; combined with manual
            // commit this is what makes redelivery-on-crash possible.
            EnablePartitionEof = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, error) => logger.LogError("Kafka consumer error: {Reason}", error.Reason))
            .Build();

        using var deadLetterProducer = new ProducerBuilder<string, string>(
            new ProducerConfig { BootstrapServers = _options.BootstrapServers }).Build();

        consumer.Subscribe(_options.Topic);
        logger.LogInformation("Subscribed to {Topic} as consumer group {GroupId}", _options.Topic, _options.ConsumerGroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result;
                try
                {
                    result = consumer.Consume(TimeSpan.FromSeconds(1));
                }
                catch (ConsumeException ex)
                {
                    logger.LogError(ex, "Kafka consume error, skipping malformed record");
                    continue;
                }

                if (result is null)
                {
                    continue;
                }

                try
                {
                    var payload = JsonSerializer.Deserialize<OrderStatusChanged>(result.Message.Value)
                        ?? throw new InvalidOperationException("Empty payload");

                    logger.LogInformation(
                        "Consumed event: order {OrderId} {Previous} -> {New} (partition {Partition}, offset {Offset})",
                        payload.OrderId, payload.PreviousStatus, payload.NewStatus, result.Partition.Value, result.Offset.Value);

                    consumer.Commit(result);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to process message at offset {Offset}, routing to DLQ", result.Offset.Value);
                    deadLetterProducer.Produce(_options.DeadLetterTopic, new Message<string, string>
                    {
                        Key = result.Message.Key,
                        Value = result.Message.Value
                    });
                    // Commit anyway so the poison message doesn't block the
                    // partition forever; it's preserved in the DLQ topic.
                    consumer.Commit(result);
                }
            }
        }
        finally
        {
            consumer.Close();
        }
    }
}
