using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class GetTenant : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/tenant");

    public string Handle([FromHeader(Name = "X-Tenant")] string tenant) => tenant;
}
