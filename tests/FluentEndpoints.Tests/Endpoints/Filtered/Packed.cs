using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed record PackedQuery(int Top, bool Desc);

sealed class Packed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/packed")
            .AddEndpointFilter(async (context, next) =>
                $"{context.Arguments.Count} {context.Arguments[0]} {await next(context)}");

    public string Handle([AsParameters] PackedQuery query) => $"{query.Top} {query.Desc}";
}
