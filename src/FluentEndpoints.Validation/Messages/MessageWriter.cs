using System.Globalization;
using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal ref struct MessageWriter
{
    private readonly List<string>? _parts;
    private readonly string? _name;
    private DefaultInterpolatedStringHandler _text;

    public MessageWriter(int length, List<string> parts)
    {
        _parts = parts;
        _text = new DefaultInterpolatedStringHandler(length, 0, CultureInfo.InvariantCulture);
    }

    public MessageWriter(int length, string? name)
    {
        _name = name;
        _text = new DefaultInterpolatedStringHandler(length, 0, CultureInfo.InvariantCulture);
    }

    public void AppendLiteral(scoped ReadOnlySpan<char> value) => _text.AppendFormatted(value);

    public void AppendFormatted(object? value, string? format, scoped ReadOnlySpan<char> key)
    {
        if (!RuleArgument.TryAppend(ref _text, value, format))
        {
            _text.AppendLiteral("{");
            _text.AppendFormatted(key);
            _text.AppendLiteral(":");
            _text.AppendFormatted(format);
            _text.AppendLiteral("}");
        }
    }

    public void AppendName()
    {
        if (_parts is null)
        {
            _text.AppendFormatted(_name);
            return;
        }

        _parts.Add(_text.ToStringAndClear());
        _text = new DefaultInterpolatedStringHandler(0, 0, CultureInfo.InvariantCulture);
    }

    public string ToStringAndClear() => _text.ToStringAndClear();
}
