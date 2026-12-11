using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Context : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/context");

    public string Handle(HttpContext httpContext) => httpContext.Request.Path;
}
