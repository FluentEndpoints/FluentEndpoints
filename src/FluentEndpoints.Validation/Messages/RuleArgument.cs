using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal static class RuleArgument
{
    private const string DateTimeFormat = "yyyy'-'MM'-'dd'T'HH':'mm':'ss.FFFFFFFK";

    public static bool TryAppend(ref DefaultInterpolatedStringHandler text, object? value, string? format)
    {
        switch (value)
        {
            case IFormattable when format is [var letter, ..]
                && (format.Contains('\0')
                    || (char.IsAsciiLetter(letter)
                        && !format.AsSpan(1).ContainsAnyExceptInRange('0', '9')
                        && format.AsSpan(1).TrimStart('0').Length > 2)):
                return false;
            case IFormattable when format is not null:
                try
                {
                    text.AppendFormatted(value, format);
                }
                catch (FormatException)
                {
                    return false;
                }

                break;
            case DateOnly date:
                text.AppendFormatted(date, "O");
                break;
            case TimeOnly time:
                text.AppendFormatted(
                    time,
                    time.Ticks % TimeSpan.TicksPerSecond == 0 ? "HH':'mm':'ss" : "HH':'mm':'ss.fffffff");
                break;
            case DateTime dateTime:
                text.AppendFormatted(dateTime, DateTimeFormat);
                break;
            case DateTimeOffset dateTime:
                text.AppendFormatted(dateTime, DateTimeFormat);
                break;
            default:
                text.AppendFormatted(value);
                break;
        }

        return true;
    }
}
