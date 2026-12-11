using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class TextBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/documented/text");

    [ProducesResponseType<string>(StatusCodes.Status400BadRequest)]
    public string Handle(string name) => name;
}
