namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Upload : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files")
            .DisableAntiforgery();

    public string Handle(IFormFile file) => $"{file.FileName} {file.Length}";
}
