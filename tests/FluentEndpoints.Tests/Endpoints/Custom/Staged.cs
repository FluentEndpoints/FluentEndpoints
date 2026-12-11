using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Scene(Paging Paging, Location Location, Tenant? Tenant, string? Note);

sealed class Staged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/staged");

    public string Handle([AsParameters] Scene scene)
        => $"{scene.Paging.Page} | {scene.Location.Description} | {scene.Tenant?.Name} | {scene.Note}";
}
