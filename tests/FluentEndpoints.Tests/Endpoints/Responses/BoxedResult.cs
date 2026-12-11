using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class BoxedResult : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/boxed-result");

    public async ValueTask<object> Handle()
    {
        await Task.Yield();
        return TypedResults.Created("/responses/boxed-result/1", "boxed");
    }
}
