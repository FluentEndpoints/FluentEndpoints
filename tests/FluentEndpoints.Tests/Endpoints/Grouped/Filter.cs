using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

struct FilterQuery
{
    public int Top { get; set; }

    public bool Desc { get; set; }
}

sealed class Filter : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/filter");

    public string Handle([AsParameters] FilterQuery query) => $"{query.Top} {query.Desc}";
}
