namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class RawStream : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/stream");

    public async Task<string> Handle(Stream body)
    {
        using var reader = new StreamReader(body);

        return await reader.ReadToEndAsync();
    }
}
