using Shared.Contracts;

namespace Catalog.GraphQl.GraphQl;

/// <summary>
/// Root query type. UsePaging/UseFiltering/UseSorting are HotChocolate
/// middleware that turn a plain IQueryable into a fully spec-compliant
/// Relay-style connection with cursor pagination, filter and sort inputs -
/// generated for free from the CLR type.
/// </summary>
public class Query
{
    [UsePaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Product> GetProducts() => ProductCatalog.Seed.AsQueryable();

    /// <summary>
    /// Resolves a single product by SKU through a DataLoader, so that N
    /// sibling fields asking for different SKUs in the same GraphQL request
    /// are automatically batched into a single lookup instead of N
    /// individual round-trips (solves the classic GraphQL N+1 problem).
    /// </summary>
    public async Task<Product?> GetProductBySkuAsync(string sku, ProductBySkuDataLoader dataLoader, CancellationToken cancellationToken) =>
        await dataLoader.LoadAsync(sku, cancellationToken);
}
