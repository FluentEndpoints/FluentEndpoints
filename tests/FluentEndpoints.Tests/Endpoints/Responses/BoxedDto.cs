using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class BoxedDto : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/boxed-dto");

    public async Task<object> Handle()
    {
        await Task.Yield();
        return new Item("boxed", 4);
    }
}
