using System.Diagnostics.CodeAnalysis;

namespace FluentEndpoints.Tests.Models;

sealed class Tag(string value) : IParsable<Tag>
{
    public static Tag Parse(string s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException(s);

    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [NotNullWhen(true)] out Tag? result)
    {
        result = s is not null && s.StartsWith("t-", StringComparison.Ordinal) ? new(s[2..]) : null;

        return result is not null;
    }

    public override string ToString() => value;
}
