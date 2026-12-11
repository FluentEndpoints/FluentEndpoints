namespace FluentEndpoints.Validation;

internal sealed class RuleSet<T> : IValidationRules<T>
{
    private readonly List<IRuleNode<T>> _nodes = [];
    private bool _frozen;
    private bool _tracksRun;

    public IRuleBuilder<T, TProperty> RuleFor<TProperty>(Func<T, TProperty?> selector, string? expression) =>
        RuleFor(selector, expression, this, guard: null);

    public ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression) =>
        RuleForEach(selector, expression, this, guard: null);

    public INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(Func<T, TProperty?> selector, string? expression)
        where TProperty : struct =>
        RuleFor(selector, expression, this, guard: null);

    public INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression)
        where TItem : struct =>
        RuleForEach(selector, expression, this, guard: null);

    public IValidationRules<T> When(Func<T, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        EnsureMutable();
        return new ConditionalRules<T>(this, node => new ConditionalNode<T>(condition, node));
    }

    public IValidationRules<T> WhenAsync(Func<T, ValidationState, ValueTask<bool>> condition)
    {
        EnsureMutable();
        return new ConditionalRules<T>(this, node => new AsyncConditionalNode<T>(condition, node));
    }

    public IValidationRules<T> WhenValid()
    {
        EnsureMutable();
        _tracksRun = true;
        return new ConditionalRules<T>(this, static node => new ValidOnlyNode<T>(node));
    }

    public void Include(IValidator<T> validator) => Include(validator, guard: null);

    public void Include<TValidator>() where TValidator : IValidator<T>, new() => Include<TValidator>(guard: null);

    public IRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        string? expression,
        IValidationRules<T> scope,
        Func<IRuleNode<T>, IRuleNode<T>>? guard)
    {
        ArgumentNullException.ThrowIfNull(selector);
        EnsureMutable();

        var member = SelectorPath.Parse(expression, nameof(selector), nameof(expression));
        return Add(
            new PropertyChain<T, TProperty>(this, scope, selector, member, DisplayName.ForSelector<T>(member)),
            guard);
    }

    public ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression,
        IValidationRules<T> scope,
        Func<IRuleNode<T>, IRuleNode<T>>? guard)
    {
        ArgumentNullException.ThrowIfNull(selector);
        EnsureMutable();

        var member = SelectorPath.Parse(expression, nameof(selector), nameof(expression));
        return Add(
            new CollectionChain<T, TItem>(this, scope, selector, member, DisplayName.ForSelector<T>(member)),
            guard);
    }

    public INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        string? expression,
        IValidationRules<T> scope,
        Func<IRuleNode<T>, IRuleNode<T>>? guard)
        where TProperty : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        EnsureMutable();

        var member = SelectorPath.Parse(expression, nameof(selector), nameof(expression));
        return Add(
            new NullablePropertyChain<T, TProperty>(this, scope, selector, member, DisplayName.ForSelector<T>(member)),
            guard);
    }

    public INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression,
        IValidationRules<T> scope,
        Func<IRuleNode<T>, IRuleNode<T>>? guard)
        where TItem : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        EnsureMutable();

        var member = SelectorPath.Parse(expression, nameof(selector), nameof(expression));
        return Add(
            new NullableCollectionChain<T, TItem>(this, scope, selector, member, DisplayName.ForSelector<T>(member)),
            guard);
    }

    public void Include(IValidator<T> validator, Func<IRuleNode<T>, IRuleNode<T>>? guard)
    {
        ArgumentNullException.ThrowIfNull(validator);
        EnsureMutable();
        Add(new IncludeNode<T>(() => validator), guard);
    }

    public void Include<TValidator>(Func<IRuleNode<T>, IRuleNode<T>>? guard) where TValidator : IValidator<T>, new()
    {
        EnsureMutable();
        Add(new IncludeNode<T>(static () => SharedValidator<TValidator>.Instance), guard);
    }

    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        Freeze();
        return _tracksRun ? ValidateTrackedAsync(instance, prefix, state) : RunAsync(instance, prefix, state);
    }

    public void Describe(List<RuleDescription> descriptions)
    {
        Freeze();
        foreach (var node in _nodes)
        {
            node.Describe(descriptions);
        }
    }

    public void EnsureMutable()
    {
        if (_frozen)
        {
            throw new InvalidOperationException(
                "A validator cannot change after it has run or been described; declare its rules in the constructor.");
        }
    }

    private void Freeze()
    {
        if (!_frozen)
        {
            _frozen = true;
        }
    }

    private TNode Add<TNode>(TNode node, Func<IRuleNode<T>, IRuleNode<T>>? guard) where TNode : IRuleNode<T>
    {
        _nodes.Add(guard is null ? node : guard(node));
        return node;
    }

    private ValueTask RunAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        for (var i = 0; i < _nodes.Count && !state.IsFull; i++)
        {
            var pending = _nodes[i].ValidateAsync(instance, prefix, state);
            if (!pending.IsCompletedSuccessfully)
            {
                return ContinueAsync(pending, i + 1, instance, prefix, state);
            }

            pending.GetAwaiter().GetResult();
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask ValidateTrackedAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        var outer = state.RunStart;
        state.RunStart = state.ErrorCount;
        try
        {
            await RunAsync(instance, prefix, state).ConfigureAwait(false);
        }
        finally
        {
            state.RunStart = outer;
        }
    }

    private async ValueTask ContinueAsync(
        ValueTask pending,
        int next,
        T instance,
        PathPrefix prefix,
        ValidationState state)
    {
        await pending.ConfigureAwait(false);
        for (var i = next; i < _nodes.Count && !state.IsFull; i++)
        {
            state.CancellationToken.ThrowIfCancellationRequested();
            await _nodes[i].ValidateAsync(instance, prefix, state).ConfigureAwait(false);
        }
    }
}
