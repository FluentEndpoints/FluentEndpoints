using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.GeneratedOnly;

sealed class NativeIntDefault : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/generated-only/nint");

    public string Handle(nint value = 0) => value.ToString(CultureInfo.InvariantCulture);
}
