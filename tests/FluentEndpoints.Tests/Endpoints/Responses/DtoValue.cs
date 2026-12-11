using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class DtoValue : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/dto-value");

    public async ValueTask<Item> Handle()
    {
        await Task.Yield();
        return new("value", 3);
    }
}
