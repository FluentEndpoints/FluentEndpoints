namespace FluentEndpoints.Validation;

internal sealed class ValidOnlyNode<T>(IRuleNode<T> node) : IRuleNode<T>
{
    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        state.ErrorCount == state.RunStart ? node.ValidateAsync(instance, prefix, state) : ValueTask.CompletedTask;

    public void Describe(List<RuleDescription> descriptions) => node.Describe(descriptions);
}
