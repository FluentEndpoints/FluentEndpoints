namespace FluentEndpoints.Validation;

internal sealed class NullableCollectionChain<T, TItem>(
    RuleSet<T> rules,
    IValidationRules<T> scope,
    Func<T, IEnumerable<TItem?>?> selector,
    string member,
    string displayName)
    : CollectionChain<T, TItem?, TItem>(rules, scope, selector, member, displayName),
        INullableCollectionRuleBuilder<T, TItem>
    where TItem : struct
{
    public INullableRuleBuilder<T, TItem> Where(Func<TItem, bool> predicate)
    {
        AddFilter(predicate);
        return this;
    }

    protected override ValueTask ValidateElementAsync(
        T instance,
        TItem? element,
        PathPrefix prefix,
        int index,
        ValidationState state) =>
        element is { } item
            ? ValidateItemAsync(instance, item, prefix, index, state)
            : ValidateMissing(instance, prefix, index, state);
}
