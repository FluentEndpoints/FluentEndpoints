using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Dto : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/dto");

    public Item Handle() => new("dto", 1);
}
