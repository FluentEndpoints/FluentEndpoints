using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed class GuardedQuery
{
    public GuardedQuery(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
    }

    public string Name { get; }
}

sealed class Guarded : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/guarded");

    public string Handle([AsParameters] GuardedQuery query) => query.Name;
}
