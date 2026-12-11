using System.Globalization;

namespace FluentEndpoints.Tests.Endpoints.Parity;

enum Shade
{
    Red,
    Green,
    Blue,
}

[Flags]
enum Perm
{
    None = 0,
    Read = 1,
    Write = 2,
}

sealed class Enums : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/enums");

    public string Handle(Shade s = Shade.Red, Perm p = Perm.None, Shade? ns = null)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{s}={(int)s} {p}={(int)p} {ns}={(ns is null ? "null" : (int)ns)}");
}
