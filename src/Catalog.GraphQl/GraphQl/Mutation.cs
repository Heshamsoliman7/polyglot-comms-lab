using System.Collections.Concurrent;
using HotChocolate.Subscriptions;
using Shared.Contracts;

namespace Catalog.GraphQl.GraphQl;

public class Mutation
{
    private static readonly ConcurrentDictionary<Guid, Order> Orders = new();

    /// <summary>
    /// Creates an order and publishes an OrderStatusChanged event onto the
    /// in-memory pub/sub topic, which any connected subscription client
    /// receives in real time over the GraphQL WebSocket transport.
    /// </summary>
    public async Task<Order> CreateOrderAsync(
        string productSku, int quantity, decimal unitPrice,
        [Service] ITopicEventSender eventSender, CancellationToken cancellationToken)
    {
        if (quantity <= 0)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Quantity must be greater than zero.")
                .SetCode("VALIDATION_ERROR")
                .Build());
        }

        var order = new Order(Guid.NewGuid(), productSku, quantity, unitPrice, OrderStatus.Pending, DateTimeOffset.UtcNow);
        Orders[order.Id] = order;

        var changeEvent = OrderStatusChanged.Create(order.Id, OrderStatus.Pending, OrderStatus.Pending);
        await eventSender.SendAsync(nameof(Subscription.OnOrderStatusChanged), changeEvent, cancellationToken);

        return order;
    }
}
