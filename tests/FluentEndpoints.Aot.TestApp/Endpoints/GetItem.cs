namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class GetItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/items/{id:int}")
            .AddEndpointFilter(async (context, next) =>
                context.GetArgument<int>(0) > 0 ? await next(context) : TypedResults.NotFound());

    public Item Handle(int id) => new($"item {id}", id);
}
