using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class CheckStock : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/stock");

    public Results<Ok<Item>, BadRequest<string>> Handle(string name, int quantity)
        => quantity <= 10 ? TypedResults.Ok(new Item(name, quantity)) : TypedResults.BadRequest("Only 10 in stock.");
}
