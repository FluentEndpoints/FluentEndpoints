using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class ExplicitGet : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/body/explicit-get");

    public string Handle([FromBody] Item item) => $"{item.Name}:{item.Quantity}";
}
