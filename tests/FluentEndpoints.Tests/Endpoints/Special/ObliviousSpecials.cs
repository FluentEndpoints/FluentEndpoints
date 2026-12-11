#nullable disable

using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class ObliviousSpecials : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/oblivious");

    public string Handle(HttpContext httpContext, ClaimsPrincipal user, CancellationToken token, Stream body)
        => "oblivious";
}
