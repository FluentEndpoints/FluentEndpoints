namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class CatchAll : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/all/{**rest}");

    public string Handle(string? rest) => rest ?? "null";
}
