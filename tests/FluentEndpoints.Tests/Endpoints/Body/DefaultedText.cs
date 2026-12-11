using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class DefaultedText : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/defaulted-text");

    public string Handle([FromBody] string text = "x") => text ?? "null";
}
