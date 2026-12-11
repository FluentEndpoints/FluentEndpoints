namespace FluentEndpoints.Tests.Endpoints.Prefixed;

sealed class InferredId : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/things");

    public string Handle(int id) => FormattableString.Invariant($"{id}");
}
