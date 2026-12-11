namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class ListItems : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/items");

    public Task<Item[]> Handle(int page, int? size)
        => Task.FromResult<Item[]>([new($"page {page}", size ?? 10)]);
}
