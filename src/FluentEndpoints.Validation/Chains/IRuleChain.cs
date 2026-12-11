namespace FluentEndpoints.Validation;

internal interface IRuleChain<T, out TValue> : IRuleOptions<T, TValue>
{
    IRuleOptions<T, TValue> AddPresenceCheck(Func<TValue, bool> isPresent);

    IRuleBuilder<T, TValue> AddDerivedValidator<TDerived>(Func<IValidator<TDerived>> resolve);

    void SetStopOnFirstFailure();

    void SetDisplayName(string displayName);

    void SetDisplayName(Func<T, string> displayName);
}
