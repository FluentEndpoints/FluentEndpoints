using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class UploadAll : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/all/{id}")
            .DisableAntiforgery();

    public string Handle(int id, [FromForm] IFormFile file, [FromForm] IFormFileCollection files)
        => $"{id}:{file.FileName}:{files.Count}";
}
