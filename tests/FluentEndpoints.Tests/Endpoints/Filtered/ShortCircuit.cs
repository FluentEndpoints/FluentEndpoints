using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class ShortCircuit : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/short-circuit")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>(TypedResults.Ok("short")));

    public string Handle() => throw new InvalidOperationException("The filter answers first.");
}
