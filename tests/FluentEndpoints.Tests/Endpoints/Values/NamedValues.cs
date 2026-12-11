using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class NamedValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/named/{key}");

    public string Handle(
        [FromRoute(Name = "key")] string k,
        [FromQuery(Name = "q")] string term,
        [FromHeader(Name = "X-Tenant")] string tenant)
        => $"{k} {term} {tenant}";
}
