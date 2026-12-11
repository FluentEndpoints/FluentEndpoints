namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class TimeLists : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/time-lists");

    public string Handle(
        DateTime[] dt,
        DateTimeOffset[] dto,
        DateOnly[] day,
        TimeOnly[] time,
        DateTime?[] ndt,
        DateTimeOffset?[] ndto,
        DateOnly?[] nday,
        TimeOnly?[] ntime)
        => string.Join(
            " | ",
            string.Join(',', dt.Select(value => Invariant($"{value:O} {value.Kind}"))),
            string.Join(',', dto.Select(value => Invariant($"{value:O}"))),
            string.Join(',', day.Select(value => Invariant($"{value:O}"))),
            string.Join(',', time.Select(value => Invariant($"{value:O}"))),
            string.Join(',', ndt.Select(value => Invariant($"{value:O} {value?.Kind}"))),
            string.Join(',', ndto.Select(value => Invariant($"{value:O}"))),
            string.Join(',', nday.Select(value => Invariant($"{value:O}"))),
            string.Join(',', ntime.Select(value => Invariant($"{value:O}"))));

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
