namespace FluentEndpoints.Tests.Endpoints.Mapping;

sealed class PatchItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPatch("/mapping/item");

    public string Handle() => "patched";
}
