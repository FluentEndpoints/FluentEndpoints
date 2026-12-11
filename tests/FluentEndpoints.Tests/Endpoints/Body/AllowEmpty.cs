using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class AllowEmpty : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/allow-empty");

    public string Handle([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] Item item)
        => item is null ? "empty" : $"{item.Name}:{item.Quantity}";
}
