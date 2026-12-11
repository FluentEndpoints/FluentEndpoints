using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Files;

sealed class Protected : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/files/protected");

    public string Handle(IFormFile file) => $"{file.FileName}:{file.Length}";
}
