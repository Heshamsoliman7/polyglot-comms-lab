using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Catalog.GraphQl.Tests;

public class GraphQlEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Query_Products_ReturnsPagedConnection()
    {
        const string query = """
        {
          "query": "{ products(first: 2) { nodes { sku name price } totalCount } }"
        }
        """;

        var response = await _client.PostAsync("/graphql", new StringContent(query, System.Text.Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var nodes = json.GetProperty("data").GetProperty("products").GetProperty("nodes");

        Assert.True(nodes.GetArrayLength() <= 2);
        Assert.True(nodes.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Query_ProductBySku_ReturnsMatchingProduct()
    {
        const string query = """
        {
          "query": "{ productBySku(sku: \"SKU-001\") { sku name } }"
        }
        """;

        var response = await _client.PostAsync("/graphql", new StringContent(query, System.Text.Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var sku = json.GetProperty("data").GetProperty("productBySku").GetProperty("sku").GetString();

        Assert.Equal("SKU-001", sku);
    }

    [Fact]
    public async Task Mutation_CreateOrder_WithZeroQuantity_ReturnsGraphQLError()
    {
        const string query = """
        {
          "query": "mutation { createOrder(productSku: \"SKU-001\", quantity: 0, unitPrice: 1.0) { id } }"
        }
        """;

        var response = await _client.PostAsync("/graphql", new StringContent(query, System.Text.Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out _));
    }
}
