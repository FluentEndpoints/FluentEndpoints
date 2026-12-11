using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class ResolvedFirst : IEndpoint
{
    public ResolvedFirst() => throw new InvalidOperationException("The endpoint is resolved before binding.");

    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/resolved-first")
            .AddEndpointFilterFactory((factory, next) => next);

    public string Handle(string name) => name;
}
