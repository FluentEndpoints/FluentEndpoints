namespace FluentEndpoints.Validation;

internal sealed class ConditionBuilder<T>(RuleSet<T> set, Func<T, bool> condition) : IConditionBuilder<T>
{
    public void Otherwise(Action<IValidationRules<T>> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        rules(set.When(instance => !condition(instance)));
    }
}
