#nullable disable

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class ObliviousArrays : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/oblivious-arrays");

    public string Handle(Uri[] links) => $"[{string.Join(',', links.Select(link => link?.ToString() ?? "null"))}]";
}
