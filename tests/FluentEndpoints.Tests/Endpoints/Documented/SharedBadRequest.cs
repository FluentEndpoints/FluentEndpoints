using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class SharedBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/shared");

    [ProducesResponseType<Item>(StatusCodes.Status400BadRequest)]
    public Results<Ok, BadRequest<ErrorBody>> Handle(string name) => TypedResults.BadRequest(new ErrorBody(name));
}
