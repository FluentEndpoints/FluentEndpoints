#nullable disable

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class ObliviousUpload : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/oblivious")
            .DisableAntiforgery();

    public string Handle(IFormFile file) => file is null ? "none" : $"{file.FileName}:{file.Length}";
}
