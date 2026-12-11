using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace FluentEndpoints.Tests.Endpoints.Values;

readonly record struct Point(int X, int Y) : IParsable<Point>, IEndpointParameterMetadataProvider
{
    public static Point Parse(string s, IFormatProvider? provider)
        => TryParse(s, provider, out var point) ? point : throw new FormatException();

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Point result)
    {
        var parts = s?.Split(',');
        result = default;

        if (parts is [var x, var y]
            && int.TryParse(x, provider, out var px)
            && int.TryParse(y, provider, out var py))
        {
            result = new(px, py);
            return true;
        }

        return false;
    }

    public static void PopulateMetadata(ParameterInfo parameter, Microsoft.AspNetCore.Builder.EndpointBuilder builder)
        => builder.Metadata.Add(new TagsAttribute($"parameter {parameter.Name}"));
}

readonly record struct Money(decimal Amount) : IParsable<Money>, IEndpointMetadataProvider
{
    public static Money Parse(string s, IFormatProvider? provider)
        => TryParse(s, provider, out var money) ? money : throw new FormatException();

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Money result)
    {
        var parsed = decimal.TryParse(s, NumberStyles.Number, provider, out var amount);
        result = new(amount);
        return parsed;
    }

    public static void PopulateMetadata(MethodInfo method, Microsoft.AspNetCore.Builder.EndpointBuilder builder)
        => builder.Metadata.Add(new TagsAttribute($"method {method.Name}"));
}

sealed class CustomValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/custom");

    public string Handle(Point point, Money money)
        => FormattableString.Invariant($"{point.X} {point.Y} {money.Amount}");
}
