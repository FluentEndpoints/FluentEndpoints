using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Paging(int Page = 1, int Size = 20);

sealed class Sorting
{
    [FromQuery(Name = "sort")]
    public string? By { get; set; }

    [FromHeader(Name = "X-Desc")]
    public bool? Descending { get; init; }
}

sealed class Listing : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/list/{id}");

    public string Handle(int id, [AsParameters] Paging paging, [AsParameters] Sorting sorting)
        => $"{id} {paging.Page}/{paging.Size} {sorting.By} {sorting.Descending}";
}
