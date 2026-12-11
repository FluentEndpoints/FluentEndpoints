using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class FloatDefaults : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/float-defaults");

    public string Handle(float ratio = 1.5f, double zero = -0.0)
        => string.Create(CultureInfo.InvariantCulture, $"{ratio:R} {zero:R} {double.IsNegative(zero)}");
}
