using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class TypedResult : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/typed-result");

    public async Task<Results<Ok<string>, NotFound>> Handle()
    {
        await Task.Yield();
        return TypedResults.Ok("typed");
    }
}
