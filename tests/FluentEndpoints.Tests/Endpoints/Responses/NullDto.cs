using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NullDto : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/null-dto");

    public Item? Handle() => null;
}
