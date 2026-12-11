namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class ClearItems : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapDelete("/items");

    public void Handle()
    {
    }
}
