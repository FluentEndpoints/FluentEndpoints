using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class ItemWithId : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/body/items/{id}");

    public string Handle(int id, Item item, string? note = null) => $"{id}:{item.Name}:{item.Quantity}:{note}";
}
