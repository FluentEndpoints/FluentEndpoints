namespace FluentEndpoints.Tests.Endpoints.Naming.Users;

sealed class Get : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/naming/users");

    public string Handle() => "users";
}
