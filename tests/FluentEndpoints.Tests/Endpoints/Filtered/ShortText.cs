using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class ShortText : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/short-text")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>("text"));

    public string Handle() => throw new InvalidOperationException("The filter answers first.");
}
