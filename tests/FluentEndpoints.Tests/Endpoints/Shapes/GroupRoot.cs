namespace FluentEndpoints.Tests.Endpoints.Shapes;

sealed class GroupRoot : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("");

    public string Handle() => "root";
}
