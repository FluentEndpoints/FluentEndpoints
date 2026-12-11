namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Boxed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/boxed");

    public object Handle() => "boxed";
}
