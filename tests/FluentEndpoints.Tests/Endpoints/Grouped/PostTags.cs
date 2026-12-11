using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record TagQuery(string[] Tags);

sealed class PostTags : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/grouped/tags");

    public string Handle([AsParameters] TagQuery query) => string.Join(",", query.Tags);
}
