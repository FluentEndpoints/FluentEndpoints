namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class RouteValue : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/route/{id}");

    public string Handle(int id) => FormattableString.Invariant($"{id}");
}
