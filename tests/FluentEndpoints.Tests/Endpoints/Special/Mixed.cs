using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class Mixed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/mixed/{id}");

    public string Handle(int id, HttpRequest? request, string name, CancellationToken token = default)
        => $"{id} {request?.Method} {name} {token.CanBeCanceled}";
}
