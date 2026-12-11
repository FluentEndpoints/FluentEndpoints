using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NullDtoTask : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/null-dto-task");

    public Task<Item?>? Handle() => null;
}
