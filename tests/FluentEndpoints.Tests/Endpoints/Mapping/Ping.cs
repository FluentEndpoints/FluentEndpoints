namespace FluentEndpoints.Tests.Endpoints.Mapping;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/mapping/ping");

    public string Handle() => "pong";
}
