using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Times : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/times");

    public string Handle(
        TimeSpan? t = null,
        Guid? g = null,
        DateTime? dt = null,
        DateTimeOffset? dto = null,
        DateOnly? day = null,
        TimeOnly? time = null,
        Uri? uri = null)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{t:c} {g} {dt:O} {dt?.Kind} {dto:O} {day:O} {time:O} {uri} {uri?.IsAbsoluteUri}");
}
