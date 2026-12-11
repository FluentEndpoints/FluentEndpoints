using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Responses;

sealed class Animal : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/responses/animal");

    public Models.Animal Handle() => new Dog("rex", "lab");
}
