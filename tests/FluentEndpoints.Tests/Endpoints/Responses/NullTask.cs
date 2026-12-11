namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class NullTask : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/null-task");

    public Task? Handle() => null;
}
