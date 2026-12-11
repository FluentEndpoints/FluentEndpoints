using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class EmptyBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/empty");

    public Results<Ok, BadRequest> Handle(string name)
        => name.Length > 0 ? TypedResults.Ok() : TypedResults.BadRequest();
}
