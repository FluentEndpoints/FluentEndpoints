#nullable disable

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class ObliviousValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/oblivious");

    public string Handle(string name) => name ?? "null";
}
