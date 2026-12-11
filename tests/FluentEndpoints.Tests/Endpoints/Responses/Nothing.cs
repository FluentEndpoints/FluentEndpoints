namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Nothing : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/nothing");

    public void Handle()
    {
    }
}
