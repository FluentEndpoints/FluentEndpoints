namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NothingAsync : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/nothing-async");

    public async Task Handle() => await Task.Yield();
}
