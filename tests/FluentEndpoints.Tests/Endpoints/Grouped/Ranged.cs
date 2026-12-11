using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

readonly struct Bounds
{
    public Bounds(int from, int to)
    {
        From = from;
        To = to;
    }

    public int From { get; }

    public int To { get; }
}

sealed class Ranged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/ranged");

    public string Handle([AsParameters] Bounds bounds) => $"{bounds.From}-{bounds.To}";
}
