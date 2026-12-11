using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class PricedValue : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/price");

    public string Handle(decimal price) => price.ToString(CultureInfo.InvariantCulture);
}
