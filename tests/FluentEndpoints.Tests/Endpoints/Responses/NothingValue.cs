namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NothingValue : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/nothing-value");

    public async ValueTask Handle() => await Task.Yield();
}
