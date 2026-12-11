using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class PresetStatus : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/preset-status")
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;

                return await next(context);
            });

    public string Handle() => "handled";
}
