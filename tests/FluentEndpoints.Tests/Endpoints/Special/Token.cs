namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Token : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/token");

    public bool Handle(CancellationToken token) => token.CanBeCanceled;
}
