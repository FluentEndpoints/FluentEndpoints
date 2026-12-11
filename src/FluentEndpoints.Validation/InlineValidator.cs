namespace FluentEndpoints.Validation;

/// <summary>
/// A validator whose rules are declared in a delegate instead of a subclass, for small cases and for tests.
/// </summary>
/// <remarks>
/// The delegate's <see cref="IValidationRules{T}"/> has no <c>When</c>, <c>WhenValid</c> or <c>WhenAsync</c>; derive
/// from <see cref="Validator{T}"/> when the rules need them.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// var validator = new InlineValidator<Order>(rules => rules
///     .RuleFor(x => x.Name)
///     .NotEmpty());
/// ]]></code>
/// </example>
public sealed class InlineValidator<T> : Validator<T>
{
    /// <summary>Creates a validator and runs <paramref name="rules"/> once to declare its rules.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public InlineValidator(Action<IValidationRules<T>> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        rules(Rules);
    }
}
