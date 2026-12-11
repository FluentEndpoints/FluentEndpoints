namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Greet : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/greet")
            .AddEndpointFilterFactory((factory, next) =>
            {
                var method = factory.MethodInfo.Name;

                return async context => $"{method}: {await next(context)}";
            });

    public string Handle(string name) => $"hello {name}";
}
