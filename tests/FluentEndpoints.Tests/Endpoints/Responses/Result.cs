using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Result : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/result");

    public IResult Handle() => TypedResults.Created("/responses/result/1", "result");
}
