using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class CountStock : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/stock");

    public int Handle(Stock stock) => stock.Counts.Count + stock.Items.Length;
}
