using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class FloatDefaults : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/parity/float-defaults")
            .ExcludeFromDescription();

    public string Handle(
        float ratio = 1.5f,
        float nan = float.NaN,
        float up = float.PositiveInfinity,
        float down = float.NegativeInfinity,
        double dnan = double.NaN,
        double dup = double.PositiveInfinity,
        double ddown = double.NegativeInfinity,
        double zero = -0.0,
        float fzero = -0.0f,
        decimal money = -0.0m,
        decimal? maybe = -0m,
        decimal? scaled = -0.0m)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"{ratio:R} {nan:R} {up:R} {down:R} {dnan:R} {dup:R} {ddown:R} {zero:R} {double.IsNegative(zero)} "
            + $"{fzero:R} {float.IsNegative(fzero)} {money} {decimal.IsNegative(money)} "
            + $"{maybe} {decimal.IsNegative(maybe.GetValueOrDefault())} {scaled} "
            + $"{decimal.IsNegative(scaled.GetValueOrDefault())}");
}
