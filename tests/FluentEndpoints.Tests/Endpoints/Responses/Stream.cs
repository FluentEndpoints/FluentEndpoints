using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Stream : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/stream");

    public async IAsyncEnumerable<Item> Handle()
    {
        yield return new("first", 1);
        await Task.Yield();
        yield return new("second", 2);
    }
}
