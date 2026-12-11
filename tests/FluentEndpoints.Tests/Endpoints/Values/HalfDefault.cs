using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class HalfDefault : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/half");

    public string Handle(Half value = default) => value.ToString(CultureInfo.InvariantCulture);
}
