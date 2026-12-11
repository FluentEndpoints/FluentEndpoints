namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Tallied : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/custom/tallied");

    public string Handle(int[] ids, Tenant tenant)
        => $"{string.Join(',', ids)} {tenant.Name}";
}
