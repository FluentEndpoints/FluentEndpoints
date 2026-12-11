using FluentEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Sample.HttpService.Endpoints.Users;

public record User(int Id, string Name);

sealed class GetUser(ILogger<GetUser> logger) : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/users/{id:int}");

    public async Task<Results<Ok<User>, NotFound>> Handle(int id)
    {
        if (id != 1)
        {
            logger.UserNotFound(id);
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new User(1, "Alice"));
    }
}
