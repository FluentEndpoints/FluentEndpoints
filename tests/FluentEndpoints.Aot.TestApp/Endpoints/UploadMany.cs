namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class UploadMany : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/many")
            .DisableAntiforgery();

    public string Handle(IFormFileCollection files) => string.Join(',', files.Select(file => file.FileName));
}
