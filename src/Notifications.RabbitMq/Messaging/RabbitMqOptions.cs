namespace Notifications.RabbitMq.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    public string Exchange { get; set; } = "orders.topic";
    public string Queue { get; set; } = "notifications.queue";
    public string RoutingKeyPattern { get; set; } = "order.status.*";

    public string DeadLetterExchange { get; set; } = "orders.dlx";
    public string DeadLetterQueue { get; set; } = "notifications.queue.dlq";

    public string RetryExchange { get; set; } = "orders.retry";
    public string RetryQueue { get; set; } = "notifications.queue.retry";
    public int RetryDelayMilliseconds { get; set; } = 5000;
    public int MaxDeliveryAttempts { get; set; } = 3;
}
