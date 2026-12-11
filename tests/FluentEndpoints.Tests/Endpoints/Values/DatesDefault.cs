using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class DatesDefault : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/dates");

    public string Handle(
        DateTime dt = default,
        DateTimeOffset dto = default,
        DateOnly day = default,
        TimeOnly time = default,
        TimeSpan span = default,
        Guid id = default)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{dt:O} {dt.Kind} {dto:O} {day:O} {time:O} {span:c} {id}");
}
