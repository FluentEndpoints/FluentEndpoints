using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class Produced : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/documented/produced").Produces<Item>(StatusCodes.Status201Created);

    public IResult Handle() => TypedResults.Created();
}
