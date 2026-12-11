namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Disposable : IEndpoint, IDisposable
{
    private readonly CancellationTokenSource _source = new();

    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/disposable");

    public string Handle() => $"disposable {_source.IsCancellationRequested}";

    public void Dispose() => _source.Dispose();
}
