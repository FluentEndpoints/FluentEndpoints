namespace FluentEndpoints.Validation;

internal sealed class ContextCheckComponent<T, TValue>(
    Func<TValue, RuleContext<T>, CancellationToken, ValueTask<bool>> check)
    : CheckComponent<T, TValue>
{
    public override ValueTask ValidateAsync(TValue value, RuleContext<T> context)
    {
        var pending = check(value, context, context.State.CancellationToken);
        if (!pending.IsCompletedSuccessfully)
        {
            return CompleteAsync(pending, value, context);
        }

        if (!pending.Result)
        {
            Fail(value, context);
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask CompleteAsync(ValueTask<bool> pending, TValue value, RuleContext<T> context)
    {
        if (!await pending.ConfigureAwait(false))
        {
            Fail(value, context);
        }
    }
}
