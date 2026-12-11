using System.Collections.Immutable;

namespace FluentEndpoints.Validation;

internal abstract class CollectionChain<T, TElement, TItem>(
    RuleSet<T> rules,
    IValidationRules<T> scope,
    Func<T, IEnumerable<TElement>?> selector,
    string member,
    string displayName)
    : RuleChain<T, TItem>(rules, scope, member, displayName), IRuleNode<T>
{
    private Func<TItem, bool>? _filter;

    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        selector(instance) switch
        {
            null => ValueTask.CompletedTask,
            ImmutableArray<TElement> { IsDefault: true } => ValueTask.CompletedTask,
            IReadOnlyList<TElement> list => ValidateListAsync(instance, list, prefix, state),
            var items => ValidateItemsAsync(instance, items, prefix, state),
        };

    public void Describe(List<RuleDescription> descriptions)
    {
        if (_filter is null)
        {
            DescribeValue(descriptions, isCollectionItem: true);
        }
    }

    protected void AddFilter(Func<TItem, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        EnsureMutable();
        var previous = _filter;
        _filter = previous is null ? predicate : item => previous(item) && predicate(item);
    }

    protected abstract ValueTask ValidateElementAsync(
        T instance,
        TElement element,
        PathPrefix prefix,
        int index,
        ValidationState state);

    protected ValueTask ValidateItemAsync(
        T instance,
        TItem item,
        PathPrefix prefix,
        int index,
        ValidationState state) =>
        _filter is { } filter && !filter(item)
            ? ValueTask.CompletedTask
            : ValidateValueAsync(instance, item, prefix, index, state);

    private ValueTask ValidateChargedAsync(
        T instance,
        TElement element,
        PathPrefix prefix,
        int index,
        ValidationState state) =>
        state.TryCharge()
            ? ValidateElementAsync(instance, element, prefix, index, state)
            : ValueTask.CompletedTask;

    private ValueTask ValidateListAsync(
        T instance,
        IReadOnlyList<TElement> list,
        PathPrefix prefix,
        ValidationState state)
    {
        for (var index = 0; index < list.Count && !state.IsFull; index++)
        {
            var pending = ValidateChargedAsync(instance, list[index], prefix, index, state);
            if (!pending.IsCompletedSuccessfully)
            {
                return ContinueListAsync(pending, list, index + 1, instance, prefix, state);
            }

            pending.GetAwaiter().GetResult();
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask ContinueListAsync(
        ValueTask pending,
        IReadOnlyList<TElement> list,
        int index,
        T instance,
        PathPrefix prefix,
        ValidationState state)
    {
        await pending.ConfigureAwait(false);
        for (; index < list.Count && !state.IsFull; index++)
        {
            state.CancellationToken.ThrowIfCancellationRequested();
            await ValidateChargedAsync(instance, list[index], prefix, index, state).ConfigureAwait(false);
        }
    }

    private ValueTask ValidateItemsAsync(
        T instance,
        IEnumerable<TElement> items,
        PathPrefix prefix,
        ValidationState state)
    {
        IEnumerator<TElement>? enumerator = items.GetEnumerator();
        try
        {
            for (var index = 0; !state.IsFull && enumerator.MoveNext(); index++)
            {
                var pending = ValidateChargedAsync(instance, enumerator.Current, prefix, index, state);
                if (!pending.IsCompletedSuccessfully)
                {
                    var continuation = ContinueItemsAsync(pending, enumerator, index + 1, instance, prefix, state);
                    enumerator = null;
                    return continuation;
                }

                pending.GetAwaiter().GetResult();
            }
        }
        finally
        {
            enumerator?.Dispose();
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask ContinueItemsAsync(
        ValueTask pending,
        IEnumerator<TElement> enumerator,
        int index,
        T instance,
        PathPrefix prefix,
        ValidationState state)
    {
        using (enumerator)
        {
            await pending.ConfigureAwait(false);
            for (; !state.IsFull && enumerator.MoveNext(); index++)
            {
                state.CancellationToken.ThrowIfCancellationRequested();
                await ValidateChargedAsync(instance, enumerator.Current, prefix, index, state).ConfigureAwait(false);
            }
        }
    }
}

internal sealed class CollectionChain<T, TItem>(
    RuleSet<T> rules,
    IValidationRules<T> scope,
    Func<T, IEnumerable<TItem?>?> selector,
    string member,
    string displayName)
    : CollectionChain<T, TItem?, TItem>(rules, scope, selector, member, displayName), ICollectionRuleBuilder<T, TItem>
{
    public IRuleBuilder<T, TItem> Where(Func<TItem, bool> predicate)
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
