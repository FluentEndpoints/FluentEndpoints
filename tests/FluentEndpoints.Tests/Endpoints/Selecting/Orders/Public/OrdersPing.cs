namespace FluentEndpoints.Tests.Endpoints.Selecting.Orders.Public;

sealed class OrdersPing : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/selecting/orders/public");

    public string Handle() => "orders";
}
