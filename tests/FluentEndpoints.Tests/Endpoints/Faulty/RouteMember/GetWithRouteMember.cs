using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Faulty.RouteMember;

sealed record RouteGroup([FromRoute] int Missing);

sealed class GetWithRouteMember : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/faulty-route");

    public string Handle([AsParameters] RouteGroup group) => $"{group.Missing}";
}
