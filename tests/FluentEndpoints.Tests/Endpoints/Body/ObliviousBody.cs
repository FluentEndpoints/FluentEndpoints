#nullable disable

using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class ObliviousBody : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/oblivious");

    public string Handle(Item item) => item is null ? "none" : $"{item.Name}:{item.Quantity}";
}
