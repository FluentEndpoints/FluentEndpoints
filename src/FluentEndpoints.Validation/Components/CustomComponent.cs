namespace FluentEndpoints.Validation;

internal sealed class CustomComponent<T, TValue>(Func<TValue, RuleContext<T>, CancellationToken, ValueTask> rule)
    : RuleComponent<T, TValue>
{
    public override ValueTask ValidateAsync(TValue value, RuleContext<T> context) =>
        rule(value, context, context.State.CancellationToken);
}
