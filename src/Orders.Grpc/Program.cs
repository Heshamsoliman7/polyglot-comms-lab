using Grpc.HealthCheck;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Orders.Grpc.Interceptors;
using Orders.Grpc.Services;

var builder = WebApplication.CreateBuilder(args);

// --- gRPC server with cross-cutting logging interceptor -------------------
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<LoggingInterceptor>();
});

// --- gRPC health checks (standard grpc.health.v1.Health service) and
//     reflection (lets grpcurl/Postman discover the service without the
//     .proto file - invaluable for debugging and demos) ---------------------
builder.Services.AddGrpcHealthChecks()
    .AddCheck("orders", () => HealthCheckResult.Healthy());
builder.Services.AddGrpcReflection();

var app = builder.Build();

app.MapGrpcService<OrdersServiceImpl>();
app.MapGrpcHealthChecksService();

if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

app.MapGet("/", () => "This service only accepts gRPC over HTTP/2. Use grpcurl or a generated client, e.g.: grpcurl -plaintext localhost:5210 list");

app.Run();

public partial class Program;
