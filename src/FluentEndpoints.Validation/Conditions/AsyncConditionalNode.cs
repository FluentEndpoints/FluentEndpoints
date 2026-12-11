namespace FluentEndpoints.Validation;

internal sealed class AsyncConditionalNode<T>(
    Func<T, ValidationState, ValueTask<bool>> condition,
    IRuleNode<T> node) : IRuleNode<T>
{
    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        var pending = condition(instance, state);
        if (!pending.IsCompletedSuccessfully)
        {
            return ContinueAsync(pending, instance, prefix, state);
        }

        return pending.Result ? node.ValidateAsync(instance, prefix, state) : ValueTask.CompletedTask;
    }

    public void Describe(List<RuleDescription> descriptions)
    {
    }

    private async ValueTask ContinueAsync(
        ValueTask<bool> pending,
        T instance,
        PathPrefix prefix,
        ValidationState state)
    {
        if (await pending.ConfigureAwait(false))
        {
            state.CancellationToken.ThrowIfCancellationRequested();
            await node.ValidateAsync(instance, prefix, state).ConfigureAwait(false);
        }
    }
}
