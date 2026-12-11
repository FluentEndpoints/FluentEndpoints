using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class EchoItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/echo");

    public Item Handle(Item item) => item;
}
