namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class DefaultRoute : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/defaulted/{page=7}");

    public string Handle(int page) => $"{page}";
}
