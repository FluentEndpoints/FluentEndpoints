using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Request : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/request");

    public string Handle(HttpRequest request) => request.Method;
}
