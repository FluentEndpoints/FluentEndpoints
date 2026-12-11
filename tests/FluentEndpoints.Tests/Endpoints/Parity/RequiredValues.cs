namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class RequiredValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/required-values");

    public string Handle(Shade s, Uri link)
        => $"{s}={(int)s} {link}";
}
