using Events.Kafka.Messaging;
using Shared.Contracts;
using Xunit;

namespace Events.Kafka.Tests;

public class KafkaOptionsTests
{
    [Fact]
    public void Defaults_AreSuitableForLocalDevelopment()
    {
        var options = new KafkaOptions();

        Assert.Equal("localhost:9092", options.BootstrapServers);
        Assert.Equal("order-events", options.Topic);
        Assert.Equal("order-events.dlq", options.DeadLetterTopic);
        Assert.False(string.IsNullOrWhiteSpace(options.ConsumerGroupId));
    }
}

public class OrderStatusChangedTests
{
    [Fact]
    public void Create_SetsProvidedStatusesAndUtcTimestamp()
    {
        var orderId = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;

        var changeEvent = OrderStatusChanged.Create(orderId, OrderStatus.Pending, OrderStatus.Shipped);

        Assert.Equal(orderId, changeEvent.OrderId);
        Assert.Equal(OrderStatus.Pending, changeEvent.PreviousStatus);
        Assert.Equal(OrderStatus.Shipped, changeEvent.NewStatus);
        Assert.True(changeEvent.OccurredAt >= before);
    }
}
