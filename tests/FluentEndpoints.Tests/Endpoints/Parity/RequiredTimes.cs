using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class RequiredTimes : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/required-times");

    public string Handle(DateTime dt, DateTimeOffset dto, DateOnly day, TimeOnly time)
        => string.Create(CultureInfo.InvariantCulture, $"{dt:O} {dt.Kind} {dto:O} {day:O} {time:O}");
}
