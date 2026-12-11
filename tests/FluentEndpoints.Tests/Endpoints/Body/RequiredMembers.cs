using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class RequiredMembers : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/required-members");

    public string Handle(Strict body) => body.Name;
}
