using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class CreateItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/items");

    public Ok<Item> Handle(Item item) => TypedResults.Ok(item);
}
