using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class UploadNamed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/named")
            .DisableAntiforgery();

    public string Handle([FromForm(Name = "doc")] IFormFile file) => $"{file.Name}:{file.FileName}:{file.Length}";
}
