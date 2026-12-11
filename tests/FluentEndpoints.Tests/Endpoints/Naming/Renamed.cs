using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints.Tests.Endpoints.Naming;

sealed class Renamed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/naming/renamed").WithName("Custom");

    public string Handle() => "renamed";
}
