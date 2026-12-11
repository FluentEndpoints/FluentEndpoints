using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class ArrayBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/array");

    public Results<Ok, BadRequest<ErrorBody[]>> Handle(string name)
        => TypedResults.BadRequest<ErrorBody[]>([new ErrorBody(name)]);
}
