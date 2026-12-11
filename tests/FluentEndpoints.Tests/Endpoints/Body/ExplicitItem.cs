using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class ExplicitItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/explicit");

    public string Handle([FromBody] Item item) => $"{item.Name}:{item.Quantity}";
}
