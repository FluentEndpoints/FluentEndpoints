namespace FluentEndpoints.Validation;

internal sealed class ValueCheckComponent<T, TValue>(Func<TValue, bool> predicate) : CheckComponent<T, TValue>
{
    public override ValueTask ValidateAsync(TValue value, RuleContext<T> context)
    {
        if (!predicate(value))
        {
            Fail(value, context);
        }

        return ValueTask.CompletedTask;
    }
}
