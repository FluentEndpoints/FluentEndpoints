using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class DtoAsync : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/dto-async");

    public async Task<Item> Handle()
    {
        await Task.Yield();
        return new("async", 2);
    }
}
