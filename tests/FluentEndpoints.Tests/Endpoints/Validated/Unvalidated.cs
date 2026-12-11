using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class Unvalidated : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/plain");

    public string Handle(Item item) => $"{item.Name}:{item.Quantity}";
}
