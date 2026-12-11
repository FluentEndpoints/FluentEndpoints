using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class OptionalPair : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/optional-pair");

    public string Handle(Pair? pair) => pair is { } value ? $"{value.A},{value.B}" : "null";
}
