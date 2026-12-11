namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class RouteOrQuery : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/either/{id}");

    public string Handle(int id, int other) => FormattableString.Invariant($"{id} {other}");
}
