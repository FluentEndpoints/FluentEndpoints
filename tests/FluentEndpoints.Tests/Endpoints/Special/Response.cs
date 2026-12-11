using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Response : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/response");

    public string Handle(HttpResponse response)
    {
        response.Headers["X-Seen"] = "yes";

        return "ok";
    }
}
