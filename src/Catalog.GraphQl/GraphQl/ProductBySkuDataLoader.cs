using GreenDonut;
using Shared.Contracts;

namespace Catalog.GraphQl.GraphQl;

/// <summary>
/// Batches multiple GetProductBySkuAsync calls that occur within the same
/// GraphQL request/execution tick into a single dictionary lookup, avoiding
/// the N+1 query problem that naive per-field resolvers introduce.
/// </summary>
public class ProductBySkuDataLoader(IBatchScheduler batchScheduler, DataLoaderOptions options)
    : BatchDataLoader<string, Product>(batchScheduler, options)
{
    protected override Task<IReadOnlyDictionary<string, Product>> LoadBatchAsync(
        IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        var result = ProductCatalog.Seed
            .Where(p => keys.Contains(p.Sku, StringComparer.OrdinalIgnoreCase))
            .ToDictionary(p => p.Sku, StringComparer.OrdinalIgnoreCase);

        return Task.FromResult<IReadOnlyDictionary<string, Product>>(result);
    }
}
