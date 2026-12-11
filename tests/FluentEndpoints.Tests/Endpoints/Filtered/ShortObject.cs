using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class ShortObject : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/short-object")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>(new Item("short", 1)));

    public string Handle() => throw new InvalidOperationException("The filter answers first.");
}
