using Grpc.Core;
using Grpc.Core.Interceptors;

namespace Orders.Grpc.Interceptors;

/// <summary>
/// Cross-cutting server interceptor that logs every unary/streaming call
/// with its outcome and latency, and translates unexpected exceptions into
/// an Internal RpcException instead of leaking stack traces to clients.
/// </summary>
public class LoggingInterceptor(ILogger<LoggingInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var response = await continuation(request, context);
            logger.LogInformation("gRPC {Method} completed in {ElapsedMs}ms", context.Method, stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (RpcException)
        {
            throw; // Already a well-formed gRPC status - let it propagate as-is.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "gRPC {Method} failed after {ElapsedMs}ms", context.Method, stopwatch.ElapsedMilliseconds);
            throw new RpcException(new Status(StatusCode.Internal, "An unexpected error occurred."));
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context, ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await continuation(request, responseStream, context);
            logger.LogInformation("gRPC stream {Method} completed in {ElapsedMs}ms", context.Method, stopwatch.ElapsedMilliseconds);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "gRPC stream {Method} failed after {ElapsedMs}ms", context.Method, stopwatch.ElapsedMilliseconds);
            throw new RpcException(new Status(StatusCode.Internal, "An unexpected error occurred."));
        }
    }
}
