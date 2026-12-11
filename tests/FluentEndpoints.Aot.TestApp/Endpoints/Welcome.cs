namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Greeter
{
    public string Welcome(string name) => $"welcome {name}";
}

sealed class Welcome(Greeter greeter) : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/welcome");

    public string Handle(string name) => greeter.Welcome(name);
}
