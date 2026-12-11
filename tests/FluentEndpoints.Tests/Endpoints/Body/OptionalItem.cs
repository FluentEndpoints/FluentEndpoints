using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class OptionalItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/optional");

    public string Handle(Item? item) => item is null ? "none" : $"{item.Name}:{item.Quantity}";
}
