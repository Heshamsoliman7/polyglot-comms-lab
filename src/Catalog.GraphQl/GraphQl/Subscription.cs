using HotChocolate.Execution;
using HotChocolate.Subscriptions;
using Shared.Contracts;

namespace Catalog.GraphQl.GraphQl;

public class Subscription
{
    /// <summary>
    /// Real-time GraphQL subscription over WebSockets/SSE. Every order
    /// mutation publishes to this topic; any number of connected clients
    /// receive the update without polling.
    /// </summary>
    [Subscribe]
    [Topic]
    public OrderStatusChanged OnOrderStatusChanged([EventMessage] OrderStatusChanged changedEvent) => changedEvent;
}
