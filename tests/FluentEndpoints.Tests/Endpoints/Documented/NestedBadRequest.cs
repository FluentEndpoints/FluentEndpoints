using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class NestedBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/documented/nested")
            .ProducesProblem(StatusCodes.Status400BadRequest);

    [ProducesResponseType<NestedError>(StatusCodes.Status400BadRequest)]
    public string Handle() => "nested";
}
