using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class BeaconedUpload : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/custom/beaconed-upload")
            .DisableAntiforgery();

    public string Handle(IFormFile file, Beacon beacon)
        => file.FileName;
}
