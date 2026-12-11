using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class OptionalNumber : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/optional-number");

    public string Handle([FromBody] int? number) => $"v{number?.ToString() ?? "null"}";
}
