namespace FluentEndpoints.Tests.Endpoints.Shapes;

class HandleBase
{
    public string Handle(int id) => "base";
}

sealed class BaseOverload : HandleBase, IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/base-overload");

    public string Handle() => "derived";
}
