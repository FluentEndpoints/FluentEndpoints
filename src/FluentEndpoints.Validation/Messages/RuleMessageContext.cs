namespace FluentEndpoints.Validation;

/// <summary>
/// The placeholders that a rule's default message can show, passed to the function given to
/// <see cref="IRuleOptions{T, TProperty}.WithDefaultMessage(Func{RuleMessageContext, RuleMessage})"/>.
/// </summary>
public readonly struct RuleMessageContext
{
    /// <summary>The display name of the member; a message held as text shows it as <c>{PropertyName}</c>.</summary>
    public RuleMessagePlaceholder PropertyName => default;
}
