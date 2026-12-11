using System.Security.Claims;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Principal : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/principal");

    public bool? Handle(ClaimsPrincipal user) => user.Identity?.IsAuthenticated;
}
