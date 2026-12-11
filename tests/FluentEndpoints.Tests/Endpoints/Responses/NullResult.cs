using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NullResult : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/null-result");

    public IResult Handle() => null!;
}
