using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed class GetTags : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/tags");

    public string Handle([AsParameters] TagQuery query) => string.Join(",", query.Tags);
}
