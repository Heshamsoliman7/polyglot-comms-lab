using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Shared.Contracts;
using Xunit;

namespace Gateway.Http.Tests;

public class OrdersApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetProducts_ReturnsSeededCatalog()
    {
        var response = await _client.GetAsync("/api/v1/products");

        response.EnsureSuccessStatusCode();
        var products = await response.Content.ReadFromJsonAsync<List<Product>>();
        Assert.NotNull(products);
        Assert.NotEmpty(products);
    }

    [Fact]
    public async Task GetProductBySku_WithUnknownSku_ReturnsProblemDetails404()
    {
        var response = await _client.GetAsync("/api/v1/products/DOES-NOT-EXIST");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_WithValidPayload_Returns201WithLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders", new { productSku = "SKU-001", quantity = 2, unitPrice = 9.99m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task CreateOrder_WithZeroQuantity_ReturnsValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders", new { productSku = "SKU-001", quantity = 0, unitPrice = 9.99m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_WithSameIdempotencyKey_ReturnsSameOrderTwice()
    {
        var request1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders")
        {
            Content = JsonContent.Create(new { productSku = "SKU-003", quantity = 1, unitPrice = 349.00m })
        };
        request1.Headers.Add("Idempotency-Key", "test-key-123");
        var response1 = await _client.SendAsync(request1);
        var order1 = await response1.Content.ReadFromJsonAsync<Order>();

        var request2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders")
        {
            Content = JsonContent.Create(new { productSku = "SKU-003", quantity = 1, unitPrice = 349.00m })
        };
        request2.Headers.Add("Idempotency-Key", "test-key-123");
        var response2 = await _client.SendAsync(request2);
        var order2 = await response2.Content.ReadFromJsonAsync<Order>();

        Assert.Equal(order1!.Id, order2!.Id);
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        response.EnsureSuccessStatusCode();
    }
}
