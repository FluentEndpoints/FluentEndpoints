namespace FluentEndpoints.Tests.Endpoints.Naming.Multiple;

sealed class TwoRoutes : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
    {
        builder.MapGet("/two-routes/a");
        builder.MapGet("/two-routes/b");
    }

    public string Handle() => "two";
}
