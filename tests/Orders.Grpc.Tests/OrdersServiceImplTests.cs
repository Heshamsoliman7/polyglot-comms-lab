using Grpc.Core;
using Orders.Grpc.Services;
using Xunit;

namespace Orders.Grpc.Tests;

public class OrdersServiceImplTests
{
    private static OrdersServiceImpl CreateService() =>
        new(Microsoft.Extensions.Logging.Abstractions.NullLogger<OrdersServiceImpl>.Instance);

    [Fact]
    public async Task CreateOrder_WithValidRequest_ReturnsPendingOrder()
    {
        var service = CreateService();
        var request = new CreateOrderRequest { ProductSku = "SKU-001", Quantity = 2, UnitPrice = 10.5 };

        var reply = await service.CreateOrder(request, new TestServerCallContext());

        Assert.Equal("SKU-001", reply.ProductSku);
        Assert.Equal(2, reply.Quantity);
        Assert.Equal("Pending", reply.Status);
        Assert.False(string.IsNullOrEmpty(reply.OrderId));
    }

    [Fact]
    public async Task CreateOrder_WithNonPositiveQuantity_ThrowsInvalidArgument()
    {
        var service = CreateService();
        var request = new CreateOrderRequest { ProductSku = "SKU-001", Quantity = 0, UnitPrice = 10.5 };

        var ex = await Assert.ThrowsAsync<RpcException>(() => service.CreateOrder(request, new TestServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
    }

    [Fact]
    public async Task GetOrder_WithUnknownId_ThrowsNotFound()
    {
        var service = CreateService();
        var request = new GetOrderRequest { OrderId = Guid.NewGuid().ToString() };

        var ex = await Assert.ThrowsAsync<RpcException>(() => service.GetOrder(request, new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task GetOrder_AfterCreate_ReturnsSameOrder()
    {
        var service = CreateService();
        var created = await service.CreateOrder(new CreateOrderRequest { ProductSku = "SKU-002", Quantity = 1, UnitPrice = 5 }, new TestServerCallContext());

        var fetched = await service.GetOrder(new GetOrderRequest { OrderId = created.OrderId }, new TestServerCallContext());

        Assert.Equal(created.OrderId, fetched.OrderId);
        Assert.Equal("SKU-002", fetched.ProductSku);
    }
}
