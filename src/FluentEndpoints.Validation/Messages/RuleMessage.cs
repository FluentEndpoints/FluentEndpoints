using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// A rule's default message, written as an interpolated string such as
/// <c>ctx => $"'{ctx.PropertyName}' must be greater than {limit}."</c>. Nothing is formatted until a failure needs
/// the message.
/// </summary>
/// <remarks>
/// A value placeholder is keyed by its expression without whitespace and <c>@</c>, such as <c>limit</c> or
/// <c>options.Max</c>; a message held as text, such as a provider's translation, shows the value as <c>{limit}</c> or
/// <c>{limit:N1}</c>.
/// </remarks>
[InterpolatedStringHandler]
public sealed class RuleMessage
{
    /// <summary>Starts the message. The compiler calls it.</summary>
    public RuleMessage(int literalLength, int formattedCount) => Segments = new((formattedCount * 2) + 1);

    internal List<(string? Literal, string? Key, object? Value, string? Format)> Segments { get; }

    /// <summary>Appends literal text. The compiler calls it.</summary>
    public void AppendLiteral(string value) => Segments.Add((value, null, null, null));

    /// <summary>
    /// Appends a placeholder that the validator fills in, such as <see cref="RuleMessageContext.PropertyName"/>. The
    /// compiler calls it.
    /// </summary>
    public void AppendFormatted(RuleMessagePlaceholder placeholder) => Segments.Add((null, null, null, null));

    /// <summary>Appends a value placeholder, keyed by its expression. The compiler calls it.</summary>
    /// <param name="value">
    /// Written in the invariant culture when a failure first needs the message: a date or time in ISO 8601,
    /// <see langword="null"/> as empty text.
    /// </param>
    /// <param name="format">The format specifier, such as <c>N1</c> in <c>{limit:N1}</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    public void AppendFormatted(
        object? value,
        string? format = null,
        [CallerArgumentExpression(nameof(value))] string? expression = null) =>
        Segments.Add((
            null,
            expression is null
                ? string.Empty
                : expression.Any(static c => c == '@' || char.IsWhiteSpace(c))
                    ? string.Concat(expression.Where(static c => c != '@' && !char.IsWhiteSpace(c)))
                    : expression,
            value,
            format));
}
