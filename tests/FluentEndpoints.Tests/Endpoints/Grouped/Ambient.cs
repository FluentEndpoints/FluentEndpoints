using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Surroundings(HttpRequest Request, CancellationToken Token, ClaimsPrincipal User);

sealed class Ambient : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/ambient");

    public string Handle([AsParameters] Surroundings scene)
        => $"{scene.Request.Method} {scene.Token.CanBeCanceled} {scene.User.Identity?.IsAuthenticated}";
}
