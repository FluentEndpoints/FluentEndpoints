namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class StreamItems : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/items/stream");

    public async IAsyncEnumerable<Item> Handle()
    {
        yield return new("first", 1);
        await Task.Yield();
        yield return new("second", 2);
    }
}
