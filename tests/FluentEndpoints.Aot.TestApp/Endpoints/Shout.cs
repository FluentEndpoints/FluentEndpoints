namespace FluentEndpoints.Aot.TestApp.Endpoints;

interface ITextFormat
{
    string Apply(string text);
}

sealed class UpperText : ITextFormat
{
    public const string Key = "upper";

    public string Apply(string text) => text.ToUpperInvariant();
}

sealed class Shout([FromKeyedServices(UpperText.Key)] ITextFormat format) : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/shout");

    public string Handle(string text) => format.Apply(text);
}
