using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Unchanged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/unchanged")
            .AddEndpointFilterFactory((factory, next) => next);

    public string Handle() => "unchanged";
}
