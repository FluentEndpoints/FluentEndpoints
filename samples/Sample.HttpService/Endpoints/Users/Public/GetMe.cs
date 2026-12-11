using FluentEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Sample.HttpService.Endpoints.Users.Public;

sealed class GetMe : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/users/me");

    public async Task<Ok<User>> Handle()
    {
        return TypedResults.Ok(new User(0, "Me"));
    }
}
