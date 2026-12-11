namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Routed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/routed/{id:int}/{name?}");

    public string Handle(int id, string? name) => $"{id} {name ?? "null"}";
}
