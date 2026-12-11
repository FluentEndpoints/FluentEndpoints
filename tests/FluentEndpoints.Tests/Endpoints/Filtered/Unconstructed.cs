using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Unconstructed : IEndpoint
{
    public Unconstructed() => throw new InvalidOperationException("The filter answers before the endpoint exists.");

    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/unconstructed")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>("filtered"));

    public string Handle() => "handled";
}
