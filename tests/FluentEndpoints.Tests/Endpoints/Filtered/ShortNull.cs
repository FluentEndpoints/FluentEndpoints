using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class ShortNull : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/short-null")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>(null));

    public string Handle() => throw new InvalidOperationException("The filter answers first.");
}
