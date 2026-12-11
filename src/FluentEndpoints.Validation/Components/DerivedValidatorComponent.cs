namespace FluentEndpoints.Validation;

internal sealed class DerivedValidatorComponent<T, TValue, TDerived>(Func<IValidator<TDerived>> resolve)
    : RuleComponent<T, TValue>
{
    public override ValueTask ValidateAsync(TValue value, RuleContext<T> context) =>
        value is TDerived derived
            ? NestedValidatorComponent<T, TDerived>.ValidateNestedAsync(resolve(), derived, context)
            : ValueTask.CompletedTask;
}
