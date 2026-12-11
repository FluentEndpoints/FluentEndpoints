namespace FluentEndpoints.Validation;

internal static class MessageFormat
{
    private const string NameKey = "PropertyName";

    public const string PropertyName = "{" + NameKey + "}";

    public static string[] Split(string? text, DefaultMessage? defaultMessage)
    {
        List<string> parts = [];
        var writer = new MessageWriter(text?.Length ?? 0, parts);
        if (text is null && defaultMessage?.Message is { } message)
        {
            foreach (var (literal, key, value, format) in message.Segments)
            {
                if (literal is not null)
                {
                    writer.AppendLiteral(literal);
                }
                else if (key is null)
                {
                    writer.AppendName();
                }
                else
                {
                    writer.AppendFormatted(value, format, key);
                }
            }
        }
        else
        {
            Write(text ?? "'{PropertyName}' is invalid.", defaultMessage, ref writer);
        }

        parts.Add(writer.ToStringAndClear());
        return [.. parts];
    }

    public static string Format(string text, DefaultMessage? defaultMessage, string? name)
    {
        var writer = new MessageWriter(text.Length, name);
        Write(text, defaultMessage, ref writer);
        return writer.ToStringAndClear();
    }

    private static void Write(string text, DefaultMessage? defaultMessage, ref MessageWriter writer)
    {
        var written = 0;
        var close = -1;
        for (var open = text.IndexOf('{'); open >= 0; open = text.IndexOf('{', open))
        {
            if (close < open)
            {
                close = text.IndexOf('}', open);
            }

            if (close < 0)
            {
                break;
            }

            var placeholder = text.AsSpan(open + 1, close - open - 1);
            if (placeholder is ['{', .. var escaped]
                && close + 1 < text.Length
                && text[close + 1] == '}'
                && (escaped.SequenceEqual(NameKey) || TryGetArgument(escaped, defaultMessage, out _, out _, out _)))
            {
                writer.AppendLiteral(text.AsSpan(written, open - written));
                writer.AppendLiteral(text.AsSpan(open + 1, close - open));
                written = open = close + 2;
            }
            else if (placeholder.SequenceEqual(NameKey))
            {
                writer.AppendLiteral(text.AsSpan(written, open - written));
                writer.AppendName();
                written = open = close + 1;
            }
            else if (TryGetArgument(placeholder, defaultMessage, out var key, out var value, out var format))
            {
                writer.AppendLiteral(text.AsSpan(written, open - written));
                writer.AppendFormatted(value, format.IsEmpty ? null : format.ToString(), key);
                written = open = close + 1;
            }
            else
            {
                open++;
            }
        }

        writer.AppendLiteral(text.AsSpan(written));
    }

    private static bool TryGetArgument(
        ReadOnlySpan<char> placeholder,
        DefaultMessage? defaultMessage,
        out ReadOnlySpan<char> key,
        out object? value,
        out ReadOnlySpan<char> format)
    {
        var end = placeholder.IndexOfAny('{', ':');
        key = end < 0 ? placeholder : placeholder[..end];
        format = end < 0 ? [] : placeholder[(end + 1)..];
        value = null;
        return (end < 0 || placeholder[end] == ':')
            && defaultMessage is not null
            && !key.SequenceEqual(NameKey)
            && defaultMessage.TryGetArgument(key, out value);
    }
}
