namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Dynamic : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/dynamic");

    public dynamic Handle() => new { Name = "dynamic" };
}
