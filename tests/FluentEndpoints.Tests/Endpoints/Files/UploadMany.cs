using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class UploadMany : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/many")
            .DisableAntiforgery();

    public string Handle(IFormFileCollection files)
        => $"{files.Count}:{string.Join(",", files.Select(file => file.FileName))}";
}
