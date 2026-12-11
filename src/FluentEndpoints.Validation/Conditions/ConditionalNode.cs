namespace FluentEndpoints.Validation;

internal sealed class ConditionalNode<T>(Func<T, bool> condition, IRuleNode<T> node) : IRuleNode<T>
{
    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        condition(instance) ? node.ValidateAsync(instance, prefix, state) : ValueTask.CompletedTask;

    public void Describe(List<RuleDescription> descriptions)
    {
    }
}
