using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Faulty.InferredBody;

sealed class GetWithBody : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/body/faulty/{id}/{version}");

    public string Handle(
        int id,
        [FromRoute] int version,
        int[] ids,
        string? filter,
        [FromQuery(Name = "q")] string? search,
        [FromHeader(Name = "X-Tenant")] string tenant,
        [FromBody] Stream raw,
        CancellationToken token,
        Item item)
        => item.Name;
}
