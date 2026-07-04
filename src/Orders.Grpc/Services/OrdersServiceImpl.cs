using System.Collections.Concurrent;
using Grpc.Core;
using Shared.Contracts;

namespace Orders.Grpc.Services;

/// <summary>
/// Implements the proto-generated OrdersService.OrdersServiceBase.
/// Uses an in-memory store to keep the sample self-contained; a real
/// service would delegate to a repository/domain layer.
/// </summary>
public class OrdersServiceImpl(ILogger<OrdersServiceImpl> logger) : OrdersService.OrdersServiceBase
{
    private static readonly ConcurrentDictionary<string, Order> Orders = new();

    public override Task<OrderReply> CreateOrder(CreateOrderRequest request, ServerCallContext context)
    {
        if (request.Quantity <= 0)
        {
            // Map domain validation onto proper gRPC status codes instead of
            // throwing generic exceptions - clients can branch on StatusCode.
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Quantity must be greater than zero."));
        }

        var order = new Order(Guid.NewGuid(), request.ProductSku, request.Quantity, (decimal)request.UnitPrice, OrderStatus.Pending, DateTimeOffset.UtcNow);
        Orders[order.Id.ToString()] = order;
        logger.LogInformation("Created order {OrderId} for {Sku} x{Quantity}", order.Id, order.ProductSku, order.Quantity);

        return Task.FromResult(ToReply(order));
    }

    public override Task<OrderReply> GetOrder(GetOrderRequest request, ServerCallContext context)
    {
        if (!Orders.TryGetValue(request.OrderId, out var order))
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Order '{request.OrderId}' was not found."));
        }

        return Task.FromResult(ToReply(order));
    }

    public override async Task StreamOrderStatus(GetOrderRequest request, IServerStreamWriter<OrderStatusUpdate> responseStream, ServerCallContext context)
    {
        if (!Orders.TryGetValue(request.OrderId, out var order))
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Order '{request.OrderId}' was not found."));
        }

        // Simulate an order progressing through its lifecycle, pushing each
        // transition to the client as it happens. The loop honors
        // cancellation so a client disconnect stops server-side work
        // immediately instead of leaking a background task.
        foreach (var status in new[] { OrderStatus.Confirmed, OrderStatus.Shipped })
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), context.CancellationToken);
            order = order with { Status = status };
            Orders[order.Id.ToString()] = order;

            await responseStream.WriteAsync(new OrderStatusUpdate
            {
                OrderId = order.Id.ToString(),
                Status = order.Status.ToString(),
                OccurredAt = DateTimeOffset.UtcNow.ToString("O")
            });
        }
    }

    private static OrderReply ToReply(Order order) => new()
    {
        OrderId = order.Id.ToString(),
        ProductSku = order.ProductSku,
        Quantity = order.Quantity,
        UnitPrice = (double)order.UnitPrice,
        Status = order.Status.ToString()
    };
}
