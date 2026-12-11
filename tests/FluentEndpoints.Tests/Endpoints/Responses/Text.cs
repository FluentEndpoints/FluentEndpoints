namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Text : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/text");

    public string Handle() => "text";
}
