using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class UploadOptional : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/optional")
            .DisableAntiforgery();

    public string Handle(IFormFile? file) => file is null ? "none" : $"{file.FileName}:{file.Length}";
}
