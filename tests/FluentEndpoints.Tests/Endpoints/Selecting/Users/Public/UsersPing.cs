namespace FluentEndpoints.Tests.Endpoints.Selecting.Users.Public;

sealed class UsersPing : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/selecting/users/public");

    public string Handle() => "users";
}
