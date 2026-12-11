namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class TextAsync : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/text-async");

    public async Task<string> Handle()
    {
        await Task.Yield();
        return "text";
    }
}
