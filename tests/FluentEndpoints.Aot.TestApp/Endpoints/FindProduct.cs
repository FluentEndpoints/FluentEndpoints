using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

enum Shade
{
    Light,
    Dark,
}

readonly record struct Sku(string Code) : IParsable<Sku>
{
    public static Sku Parse(string s, IFormatProvider? provider)
        => TryParse(s, provider, out var sku) ? sku : throw new FormatException();

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Sku result)
    {
        result = new(s ?? string.Empty);

        return s?.StartsWith("SKU-", StringComparison.Ordinal) == true;
    }
}

sealed class FindProduct : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/products/{shade}");

    public string Handle([FromRoute] Shade shade, [FromQuery] DateOnly day, Sku sku)
        => $"{shade} {day:yyyy-MM-dd} {sku.Code}";
}
