using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Nullables : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/nullables");

    public string Handle(int? a, Guid? g, Shade? s, DateTime? d, bool? b, string? t, Uri? link)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{a?.ToString() ?? "null"} {g?.ToString() ?? "null"} {s?.ToString() ?? "null"} "
            + $"{d?.ToString("O") ?? "null"} {b?.ToString() ?? "null"} {t ?? "null"} {link?.ToString() ?? "null"}");
}
