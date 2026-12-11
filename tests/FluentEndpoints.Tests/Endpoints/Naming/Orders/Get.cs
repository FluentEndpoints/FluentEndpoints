namespace FluentEndpoints.Tests.Endpoints.Naming.Orders;

sealed class Get : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/naming/orders");

    public string Handle() => "orders";
}
