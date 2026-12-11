using System.Runtime.CompilerServices;
using System.Text;

namespace FluentEndpoints.Validation;

internal static class DisplayName
{
    public static string ForMember(string member)
    {
        var builder = new StringBuilder(member.Length + 4);
        for (var i = 0; i < member.Length; i++)
        {
            var current = member[i];
            if (i > 0 && char.IsUpper(current))
            {
                var previous = member[i - 1];
                var startsWord = char.IsLower(previous)
                    || char.IsDigit(previous)
                    || (char.IsUpper(previous) && i + 1 < member.Length && char.IsLower(member[i + 1]));
                if (startsWord)
                {
                    builder.Append(' ');
                }
            }

            builder.Append(current);
        }

        return builder.ToString();
    }

    public static string ForType(Type type)
    {
        var name = (Nullable.GetUnderlyingType(type) ?? type).Name;
        var arity = name.IndexOf('`');
        return ForMember(arity < 0 ? name : name[..arity]);
    }

    public static string ForSelector<T>(string member) =>
        member.Length == 0 ? ForType(typeof(T)) : ForMember(member);

    public static string ForComparand<T>(
        Delegate comparand,
        string? expression,
        [CallerArgumentExpression(nameof(comparand))] string? comparandName = null,
        [CallerArgumentExpression(nameof(expression))] string? expressionName = null)
    {
        ArgumentNullException.ThrowIfNull(comparand, comparandName);
        return ForSelector<T>(SelectorPath.Parse(expression, comparandName, expressionName));
    }
}
