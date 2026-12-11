using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class CreateItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/items");

    public string Handle(Item item) => $"{item.Name}:{item.Quantity}";
}
