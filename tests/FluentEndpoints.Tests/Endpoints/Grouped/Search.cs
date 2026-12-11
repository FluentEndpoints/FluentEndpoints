using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record SearchQuery(
    string Area,
    int Page,
    [FromQuery(Name = "q")] string? Term,
    [FromHeader(Name = "X-Tenant")] string Tenant);

sealed class Search : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/search/{area}");

    public string Handle([AsParameters] SearchQuery query)
        => $"{query.Area} {query.Page} {query.Term} {query.Tenant}";
}
