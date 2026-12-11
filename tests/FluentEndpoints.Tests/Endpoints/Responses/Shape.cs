using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Shape : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/shape");

    public Models.Shape Handle() => new Circle(2);
}
