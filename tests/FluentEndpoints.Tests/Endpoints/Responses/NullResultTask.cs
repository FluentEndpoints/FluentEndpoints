using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NullResultTask : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/null-result-task");

    public Task<IResult?>? Handle() => null;
}
