namespace FluentEndpoints.Validation;

internal interface IRuleNode<in T>
{
    ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state);

    void Describe(List<RuleDescription> descriptions);
}
