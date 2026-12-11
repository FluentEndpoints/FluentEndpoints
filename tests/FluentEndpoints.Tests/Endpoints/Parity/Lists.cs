using Microsoft.Extensions.Primitives;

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
        => $"{Display.Join(ni)} {Display.Join(sa)} {Display.Join(sh)} "
            + $"{Display.Join(dts?.Select(d => d.ToString("O")).ToArray())} "
            + $"{(sv is { } values ? $"{values.Count}:{values}" : "null")} "
            + $"{Display.Join(os)} {Display.Join(links)} {Display.Join(nsh)}";
}
