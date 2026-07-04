namespace Shared.Contracts;

/// <summary>
/// RFC 7807-friendly, protocol-agnostic error payload. The HTTP gateway maps
/// this straight onto ProblemDetails; gRPC maps it onto Status metadata;
/// GraphQL maps it onto error extensions - so all four transports report
/// failures in a consistent, machine-parseable shape.
/// </summary>
public record ErrorPayload(string Code, string Message, IReadOnlyDictionary<string, string>? Details = null);

public static class ProductCatalog
{
    public static readonly IReadOnlyList<Product> Seed =
    [
        new Product("SKU-001", "Mechanical Keyboard", 89.99m, 42),
        new Product("SKU-002", "Wireless Mouse", 29.99m, 120),
        new Product("SKU-003", "4K Monitor", 349.00m, 15),
        new Product("SKU-004", "USB-C Dock", 59.50m, 60),
    ];
}

public record Product(string Sku, string Name, decimal Price, int StockQuantity);
