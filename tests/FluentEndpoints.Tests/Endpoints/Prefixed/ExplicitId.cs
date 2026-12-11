using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Prefixed;

sealed class ExplicitId : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/explicit");

    public string Handle([FromRoute] int id) => FormattableString.Invariant($"{id}");
}
