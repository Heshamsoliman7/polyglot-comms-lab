using Grpc.Core;

namespace Orders.Grpc.Tests;

/// <summary>
/// Minimal fake ServerCallContext so service methods can be unit-tested
/// without spinning up a real gRPC server/channel.
/// </summary>
public class TestServerCallContext(CancellationToken cancellationToken = default) : ServerCallContext
{
    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;

    protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
        throw new NotSupportedException();

    protected override string MethodCore => "test-method";
    protected override string HostCore => "localhost";
    protected override string PeerCore => "test-peer";
    protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
    protected override Metadata RequestHeadersCore { get; } = [];
    protected override CancellationToken CancellationTokenCore { get; } = cancellationToken;
    protected override Metadata ResponseTrailersCore { get; } = [];
    protected override Status StatusCore { get; set; }
    protected override WriteOptions? WriteOptionsCore { get; set; }
    protected override AuthContext AuthContextCore { get; } = new("test", new Dictionary<string, List<AuthProperty>>());
}
