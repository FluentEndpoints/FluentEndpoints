using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Aliased([FromQuery(Name = "page")] string? Alias);

sealed class Mirrored : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/mirrored");

    public string Handle(int page, [AsParameters] Paging paging, [AsParameters] Aliased aliased)
        => $"{page} {paging.Page}/{paging.Size} {aliased.Alias}";
}
