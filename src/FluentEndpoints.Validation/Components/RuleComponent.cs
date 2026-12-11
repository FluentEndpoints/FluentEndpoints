namespace FluentEndpoints.Validation;

internal abstract class RuleComponent<T, TValue>
{
    public abstract ValueTask ValidateAsync(TValue value, RuleContext<T> context);
}
