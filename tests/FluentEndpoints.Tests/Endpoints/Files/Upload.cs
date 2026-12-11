using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class Upload : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/upload")
            .DisableAntiforgery();

    public string Handle(IFormFile file) => $"{file.FileName}:{file.Length}";
}
