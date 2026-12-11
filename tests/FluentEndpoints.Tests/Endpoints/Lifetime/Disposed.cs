namespace FluentEndpoints.Tests.Endpoints.Lifetime;

sealed class Disposed : IEndpoint, IDisposable
{
    public static int Disposals;

    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/lifetime/disposed");

    public string Handle() => "disposed";

    public void Dispose() => Interlocked.Increment(ref Disposals);
}
