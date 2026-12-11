using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class DefaultedNumber : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/defaulted-number");

    public string Handle([FromBody] int? number = 5) => $"v{number?.ToString() ?? "null"}";
}
