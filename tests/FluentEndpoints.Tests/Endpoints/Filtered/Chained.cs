using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Chained : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/chained")
            .AddEndpointFilter(async (context, next) => $"A({await next(context)})")
            .AddEndpointFilter(async (context, next) => $"B({await next(context)})");

    public string Handle() => "handle";
}
