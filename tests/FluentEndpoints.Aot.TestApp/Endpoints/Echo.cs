namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Echo : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/echo");

    public async Task<string> Handle(HttpRequest request, Stream body, CancellationToken token)
    {
        using var reader = new StreamReader(body);

        return $"{request.Method} {await reader.ReadToEndAsync(token)}";
    }
}
