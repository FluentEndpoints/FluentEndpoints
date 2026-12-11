namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class UncheckedItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/items/unchecked")
            .DisableValidation();

    public Task Handle(Item item) => Task.CompletedTask;
}
