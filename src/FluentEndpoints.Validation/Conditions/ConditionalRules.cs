namespace FluentEndpoints.Validation;

internal sealed class ConditionalRules<T>(
    RuleSet<T> rules,
    Func<IRuleNode<T>, IRuleNode<T>> guard) : IValidationRules<T>
{
    public IRuleBuilder<T, TProperty> RuleFor<TProperty>(Func<T, TProperty?> selector, string? expression) =>
        rules.RuleFor(selector, expression, this, guard);

    public ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression) =>
        rules.RuleForEach(selector, expression, this, guard);

    public INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(Func<T, TProperty?> selector, string? expression)
        where TProperty : struct =>
        rules.RuleFor(selector, expression, this, guard);

    public INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression)
        where TItem : struct =>
        rules.RuleForEach(selector, expression, this, guard);

    public void Include(IValidator<T> validator) => rules.Include(validator, guard);

    public void Include<TValidator>() where TValidator : IValidator<T>, new() => rules.Include<TValidator>(guard);
}
