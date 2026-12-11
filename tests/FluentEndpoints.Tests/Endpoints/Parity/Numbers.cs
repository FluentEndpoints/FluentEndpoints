using System.Globalization;
using System.Numerics;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Numbers : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/numbers");

    public string Handle(
        int i = 0,
        double d = 0,
        decimal m = 0,
        long l = 0,
        byte by = 0,
        float fl = 0,
        Half? h = null,
        BigInteger? big = null,
        UInt128? u = null,
        bool f = false,
        char c = 'x',
        nint? ni = null)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{i} {d:R} {m} {l} {by} {fl:R} {h} {big} {u} {f} {(int)c} {ni}");
}
