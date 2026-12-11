namespace FluentEndpoints.Tests.Endpoints.Mapping;

sealed class DeleteItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapDelete("/mapping/item");

    public string Handle() => "deleted";
}
