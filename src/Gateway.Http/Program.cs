using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

// --- Observability & docs -------------------------------------------------
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy());

// --- API versioning (URL segment: /api/v{version}/...) --------------------
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// --- Resilient outbound HTTP client (used to call other services) ---------
builder.Services.AddHttpClient("orders-grpc-gateway")
    .AddStandardResilienceHandler();

// --- Rate limiting: protect the API from noisy/abusive clients ------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// --- Consistent, RFC 7807 problem-details responses for all failures ------
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString() })
        });
    }
});

ApiVersionSet versionSet = app.NewApiVersionSet()
    .HasApiVersion(new ApiVersion(1, 0))
    .ReportApiVersions()
    .Build();

var api = app.MapGroup("/api/v{version:apiVersion}")
    .WithApiVersionSet(versionSet);

// In-memory idempotency store: guards POST /orders against duplicate
// submissions when a client retries after a timeout (best practice for
// unsafe HTTP verbs behind flaky networks/load balancers).
var idempotencyStore = new ConcurrentDictionary<string, Order>();
var orders = new ConcurrentDictionary<Guid, Order>();

api.MapGet("/products", () => Results.Ok(ProductCatalog.Seed))
    .WithName("GetProducts")
    .MapToApiVersion(1.0)
    .Produces<IReadOnlyList<Product>>(StatusCodes.Status200OK);

api.MapGet("/products/{sku}", (string sku) =>
{
    var product = ProductCatalog.Seed.FirstOrDefault(p => p.Sku.Equals(sku, StringComparison.OrdinalIgnoreCase));
    return product is null
        ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Product not found", detail: $"No product with SKU '{sku}'.")
        : Results.Ok(product);
})
.WithName("GetProductBySku")
.MapToApiVersion(1.0)
.Produces<Product>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status404NotFound);

api.MapGet("/orders/{id:guid}", (Guid id) =>
    orders.TryGetValue(id, out var order)
        ? Results.Ok(order)
        : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Order not found"))
    .WithName("GetOrderById")
    .MapToApiVersion(1.0);

api.MapPost("/orders", (CreateOrderRequest request, HttpRequest httpRequest) =>
{
    // Idempotency-Key header: replaying the same key returns the original
    // response instead of creating a duplicate order (best practice for
    // POST endpoints that may be retried by clients or proxies).
    var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
    if (!string.IsNullOrEmpty(idempotencyKey) && idempotencyStore.TryGetValue(idempotencyKey, out var existing))
    {
        return Results.Ok(existing);
    }

    if (request.Quantity <= 0)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Quantity)] = ["Quantity must be greater than zero."]
        });
    }

    var order = new Order(Guid.NewGuid(), request.ProductSku, request.Quantity, request.UnitPrice, OrderStatus.Pending, DateTimeOffset.UtcNow);
    orders[order.Id] = order;
    if (!string.IsNullOrEmpty(idempotencyKey))
    {
        idempotencyStore[idempotencyKey] = order;
    }

    return Results.Created($"/api/v1/orders/{order.Id}", order);
})
.WithName("CreateOrder")
.MapToApiVersion(1.0)
.Produces<Order>(StatusCodes.Status201Created)
.ProducesValidationProblem();

app.Run();

record CreateOrderRequest(string ProductSku, int Quantity, decimal UnitPrice);

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program;
