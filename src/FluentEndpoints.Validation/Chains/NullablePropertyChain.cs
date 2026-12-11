namespace FluentEndpoints.Validation;

internal sealed class NullablePropertyChain<T, TProperty>(
    RuleSet<T> rules,
    IValidationRules<T> scope,
    Func<T, TProperty?> selector,
    string member,
    string displayName)
    : RuleChain<T, TProperty>(rules, scope, member, displayName), IRuleNode<T>, INullableRuleBuilder<T, TProperty>
    where TProperty : struct
{
    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        selector(instance) is { } value
            ? ValidateValueAsync(instance, value, prefix, -1, state)
            : ValidateMissing(instance, prefix, -1, state);

    public void Describe(List<RuleDescription> descriptions) => DescribeValue(descriptions, isCollectionItem: false);
}
