using System.Text;

namespace FluentEndpoints.Validation;

internal static class SelectorPath
{
    public static string Parse(string? expression, string? selectorName, string? expressionName)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new ArgumentException(
                $"The selector's source text was not supplied; leave the {expressionName} argument to the compiler.",
                expressionName);
        }

        return TryParse(RemoveComments(expression)) ?? throw new ArgumentException(
            $"Cannot use '{expression}' as a rule selector. " +
            "Use a lambda that returns its parameter or one of its properties or fields, such as 'x => x.Name'; " +
            "validate nested objects with SetValidator or ChildRules.",
            selectorName);
    }

    private static string? TryParse(string text)
    {
        var arrow = text.IndexOf("=>", StringComparison.Ordinal);
        if (arrow < 0 || ParseParameter(text[..arrow]) is not { } parameter)
        {
            return null;
        }

        var body = string.Concat(text[(arrow + 2)..].Where(c => !char.IsWhiteSpace(c) && c != '@'));
        if (body == parameter)
        {
            return string.Empty;
        }

        if (body.StartsWith($"{parameter}.", StringComparison.Ordinal))
        {
            var member = body[(parameter.Length + 1)..];
            return IsIdentifier(member) ? member : null;
        }

        return null;
    }

    private static string? ParseParameter(string text)
    {
        var parameter = text.Trim();
        if (parameter.StartsWith("static", StringComparison.Ordinal)
            && (parameter.Length == 6 || !IsIdentifierPart(parameter[6])))
        {
            parameter = parameter[6..].TrimStart();
        }

        var close = parameter.LastIndexOf(')');
        if (close >= 0)
        {
            var list = parameter[..close].TrimEnd();
            var start = list.Length;
            while (start > 0 && IsIdentifierPart(list[start - 1]))
            {
                start--;
            }

            parameter = list[start..];
        }

        parameter = parameter.Replace("@", string.Empty, StringComparison.Ordinal);
        return IsIdentifier(parameter) ? parameter : null;
    }

    private static string RemoveComments(string text)
    {
        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '/' && i + 1 < text.Length && text[i + 1] is '/' or '*')
            {
                var lineComment = text[i + 1] == '/';
                var end = lineComment ? text.IndexOf('\n', i) : text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    break;
                }

                builder.Append(' ');
                i = lineComment ? end : end + 1;
                continue;
            }

            builder.Append(text[i]);
        }

        return builder.ToString();
    }

    private static bool IsIdentifier(string text) =>
        text.Length > 0 && (char.IsLetter(text[0]) || text[0] == '_') && text.All(IsIdentifierPart);

    private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';
}
