using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class AttributeBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/attribute");

    [ProducesResponseType<ErrorBody>(StatusCodes.Status400BadRequest)]
    public string Handle(string name) => name;
}
