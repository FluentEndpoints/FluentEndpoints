namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Combined : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/combined/{id}");

    public string Handle(int id, Paging paging, Tenant tenant)
        => $"{id} {paging.Page} {tenant.Name}";
}
