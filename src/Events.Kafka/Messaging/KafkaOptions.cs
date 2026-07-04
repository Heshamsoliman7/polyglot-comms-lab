namespace Events.Kafka.Messaging;

public class KafkaOptions
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = "localhost:9092";
    public string Topic { get; set; } = "order-events";
    public string DeadLetterTopic { get; set; } = "order-events.dlq";
    public string ConsumerGroupId { get; set; } = "notifications-analytics";
}
