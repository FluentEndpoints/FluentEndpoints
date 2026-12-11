using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Rewritten : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/rewritten")
            .AddEndpointFilter(async (context, next) =>
            {
                context.Arguments[0] = "filtered";
                context.HttpContext.Response.Headers["X-Filter"] = "ran";

                return await next(context);
            });

    public string Handle(string name) => name;
}
