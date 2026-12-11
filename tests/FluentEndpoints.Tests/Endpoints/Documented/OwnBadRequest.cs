using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class OwnBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/own");

    public Results<Ok, BadRequest<ErrorBody>> Handle(string name) => TypedResults.BadRequest(new ErrorBody(name));
}
