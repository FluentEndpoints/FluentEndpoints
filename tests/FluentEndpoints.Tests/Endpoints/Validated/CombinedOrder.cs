using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class CombinedOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/combined");

    public string Handle(Order order, [AsParameters] Page page) => $"{order.Name}:{page.Number}";
}
