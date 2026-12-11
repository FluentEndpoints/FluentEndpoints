using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class DefaultedCount : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/defaulted-count");

    public string Handle([FromBody] int count = 5) => $"v{count}";
}
