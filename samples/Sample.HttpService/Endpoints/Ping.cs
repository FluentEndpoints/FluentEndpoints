using FluentEndpoints;

namespace Sample.HttpService.Endpoints;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/ping");

    public string Handle() => "pong";
}
