namespace FluentEndpoints.Validation;

internal abstract class RuleChain<T, TValue>(
    RuleSet<T> rules,
    IValidationRules<T> scope,
    string member,
    string displayName)
    : IRuleChain<T, TValue>
{
    private readonly List<RuleComponent<T, TValue>> _components = [];
    private List<CheckComponent<T, TValue>>? _presenceChecks;
    private Func<T, string> _displayName = _ => displayName;
    private bool _stopOnFirstFailure;
    private CheckComponent<T, TValue>? _lastCheck;

    private CheckComponent<T, TValue> LastCheck
    {
        get
        {
            rules.EnsureMutable();
            return _lastCheck ?? throw new InvalidOperationException(
                "Rule options apply to the last rule, and this chain has no rule yet.");
        }
    }

    public IRuleOptions<T, TValue> Must(Func<TValue, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return AddCheck(new ValueCheckComponent<T, TValue>(predicate));
    }

    public IRuleOptions<T, TValue> Must(Func<TValue, RuleContext<T>, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return AddContextCheck((value, context, _) => new ValueTask<bool>(predicate(value, context)));
    }

    public IRuleOptions<T, TValue> MustAsync(Func<TValue, CancellationToken, ValueTask<bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return AddContextCheck((value, _, cancellationToken) => predicate(value, cancellationToken));
    }

    public IRuleOptions<T, TValue> MustAsync(Func<TValue, RuleContext<T>, CancellationToken, ValueTask<bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return AddContextCheck(predicate);
    }

    public IRuleOptions<T, TValue> AddPresenceCheck(Func<TValue, bool> isPresent)
    {
        ArgumentNullException.ThrowIfNull(isPresent);
        var check = new ValueCheckComponent<T, TValue>(isPresent);
        AddCheck(check);
        (_presenceChecks ??= []).Add(check);
        return this;
    }

    public IRuleBuilder<T, TValue> Custom(Action<TValue, RuleContext<T>> rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Add(new CustomComponent<T, TValue>((value, context, _) =>
        {
            rule(value, context);
            return ValueTask.CompletedTask;
        }));
        return this;
    }

    public IRuleBuilder<T, TValue> CustomAsync(Func<TValue, RuleContext<T>, CancellationToken, ValueTask> rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Add(new CustomComponent<T, TValue>(rule));
        return this;
    }

    public IRuleBuilder<T, TValue> SetValidator(IValidator<TValue> validator)
    {
        ArgumentNullException.ThrowIfNull(validator);
        Add(new NestedValidatorComponent<T, TValue>(() => validator));
        return this;
    }

    public IRuleBuilder<T, TValue> SetValidator<TValidator>() where TValidator : IValidator<TValue>, new()
    {
        Add(new NestedValidatorComponent<T, TValue>(static () => SharedValidator<TValidator>.Instance));
        return this;
    }

    public IRuleBuilder<T, TValue> SetDerivedValidator<TDerived, TValidator>()
        where TValidator : IValidator<TDerived>, new() =>
        AddDerivedValidator<TDerived>(static () => SharedValidator<TValidator>.Instance);

    public IRuleBuilder<T, TValue> AddDerivedValidator<TDerived>(Func<IValidator<TDerived>> resolve)
    {
        if (!typeof(TValue).IsAssignableFrom(typeof(TDerived)))
        {
            throw new InvalidOperationException(
                $"'{typeof(TDerived)}' is not '{typeof(TValue)}' or a type derived from it.");
        }

        Add(new DerivedValidatorComponent<T, TValue, TDerived>(resolve));
        return this;
    }

    public IRuleBuilder<T, TNext> RuleFor<TNext>(Func<T, TNext?> selector, string? expression) =>
        scope.RuleFor(selector, expression);

    public ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression) =>
        scope.RuleForEach(selector, expression);

    public INullableRuleBuilder<T, TNext> RuleFor<TNext>(Func<T, TNext?> selector, string? expression)
        where TNext : struct =>
        scope.RuleFor(selector, expression);

    public INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        string? expression)
        where TItem : struct =>
        scope.RuleForEach(selector, expression);

    public void SetStopOnFirstFailure()
    {
        rules.EnsureMutable();
        _stopOnFirstFailure = true;
    }

    public void SetDisplayName(string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        rules.EnsureMutable();
        _displayName = _ => displayName;
    }

    public void SetDisplayName(Func<T, string> displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        rules.EnsureMutable();
        _displayName = displayName;
    }

    public IRuleOptions<T, TValue> WithMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        LastCheck.Message = message;
        return this;
    }

    public IRuleOptions<T, TValue> WithMessage(Func<T, TValue, string> messageFactory)
    {
        ArgumentNullException.ThrowIfNull(messageFactory);
        LastCheck.MessageFactory = messageFactory;
        return this;
    }

    public IRuleOptions<T, TValue> WithDefaultMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        LastCheck.DefaultText = message;
        return this;
    }

    public IRuleOptions<T, TValue> WithDefaultMessage(Func<RuleMessageContext, RuleMessage> message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var check = LastCheck;
        check.DefaultText = null;
        check.DefaultMessage = new DefaultMessage(message);
        return this;
    }

    public IRuleOptions<T, TValue> WithErrorCode(string errorCode)
    {
        ArgumentNullException.ThrowIfNull(errorCode);
        LastCheck.ErrorCode = errorCode;
        return this;
    }

    public IRuleOptions<T, TValue> WithMetadata(IRuleMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        LastCheck.Metadata.Add(metadata);
        return this;
    }

    protected void EnsureMutable() => rules.EnsureMutable();

    protected void DescribeValue(List<RuleDescription> descriptions, bool isCollectionItem)
    {
        foreach (var check in _components.OfType<CheckComponent<T, TValue>>())
        {
            foreach (var metadata in check.Metadata)
            {
                descriptions.Add(new RuleDescription(member, metadata, isCollectionItem));
            }
        }
    }

    protected ValueTask ValidateMissing(T instance, PathPrefix prefix, int index, ValidationState state)
    {
        if (_presenceChecks is not null)
        {
            var context = new RuleContext<T>(instance, prefix, member, index, _displayName, state);
            var errorsBefore = state.ErrorCount;
            foreach (var check in _presenceChecks)
            {
                check.FailMissing(context);
                if (ShouldStop(state, errorsBefore))
                {
                    break;
                }
            }
        }

        return ValueTask.CompletedTask;
    }

    protected ValueTask ValidateValueAsync(
        T instance,
        TValue value,
        PathPrefix prefix,
        int index,
        ValidationState state)
    {
        var context = new RuleContext<T>(instance, prefix, member, index, _displayName, state);
        var errorsBefore = state.ErrorCount;
        for (var i = 0; i < _components.Count; i++)
        {
            var pending = _components[i].ValidateAsync(value, context);
            if (!pending.IsCompletedSuccessfully)
            {
                return ContinueAsync(pending, i + 1, value, context, errorsBefore);
            }

            pending.GetAwaiter().GetResult();
            if (ShouldStop(state, errorsBefore))
            {
                break;
            }
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask ContinueAsync(
        ValueTask pending,
        int next,
        TValue value,
        RuleContext<T> context,
        int errorsBefore)
    {
        await pending.ConfigureAwait(false);
        for (var i = next; i < _components.Count && !ShouldStop(context.State, errorsBefore); i++)
        {
            await _components[i].ValidateAsync(value, context).ConfigureAwait(false);
        }
    }

    private bool ShouldStop(ValidationState state, int errorsBefore) =>
        state.IsFull || (_stopOnFirstFailure && state.ErrorCount > errorsBefore);

    private RuleChain<T, TValue> AddContextCheck(
        Func<TValue, RuleContext<T>, CancellationToken, ValueTask<bool>> check) =>
        AddCheck(new ContextCheckComponent<T, TValue>(check));

    private void Add(RuleComponent<T, TValue> component)
    {
        rules.EnsureMutable();
        _components.Add(component);
    }

    private RuleChain<T, TValue> AddCheck(CheckComponent<T, TValue> check)
    {
        Add(check);
        _lastCheck = check;
        return this;
    }
}
