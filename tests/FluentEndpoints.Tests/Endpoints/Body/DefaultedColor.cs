using FluentEndpoints.Tests.Endpoints.Values;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class DefaultedColor : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/body/defaulted-color")
            .ExcludeFromDescription();

    public string Handle([FromBody] Color? color = Color.Blue) => $"{color}";
}
