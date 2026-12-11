using FluentEndpoints.Tests.Endpoints.Validated;
using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints.Tests.Endpoints.Faulty.WrongChoice;

sealed class PostWithWrongChoice : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => Choose(builder.MapPost("/chosen/faulty"));

    public string Handle(Item item) => item.Name;

    private static void Choose(IEndpointConventionBuilder endpoint) => endpoint.AddValidation<OrderValidator>();
}
