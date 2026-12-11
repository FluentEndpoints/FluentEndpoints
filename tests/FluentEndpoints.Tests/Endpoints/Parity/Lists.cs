using Microsoft.Extensions.Primitives;
using static FluentEndpoints.Tests.Endpoints.Parity.Display;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Lists : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/lists");

    public string Handle(
        int?[] ni,
        string[] sa,
        Shade[] sh,
        DateTime[]? dts,
        StringValues? sv,
        string?[]? os,
        Uri[]? links,
        Shade?[]? nsh)
        => $"{Join(ni)} {Join(sa)} {Join(sh)} {Join(dts?.Select(d => d.ToString("O")).ToArray())} "
            + $"{(sv is { } values ? $"{values.Count}:{values}" : "null")} {Join(os)} {Join(links)} {Join(nsh)}";
}
