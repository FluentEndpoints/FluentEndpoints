using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Faulty.FormAndBody;

sealed class PostWithFormAndIds : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files/faulty")
            .DisableAntiforgery();

    public string Handle(IFormFile file, int[] ids) => $"{file.FileName}:{ids.Length}";
}
