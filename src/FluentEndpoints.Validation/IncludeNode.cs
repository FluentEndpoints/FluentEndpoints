using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal sealed class IncludeNode<T>(Func<IValidator<T>> resolve) : IRuleNode<T>
{
    public ValueTask ValidateAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        var validator = resolve();
        return validator is IRuleNode<T> rules
            ? rules.ValidateAsync(instance, prefix.Nest(validator), state)
            : ValidateForeignAsync(validator, instance, prefix, state);
    }

    public void Describe(List<RuleDescription> descriptions)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (resolve() is IRuleNode<T> rules)
        {
            rules.Describe(descriptions);
        }
    }

    private static async ValueTask ValidateForeignAsync(
        IValidator<T> validator,
        T instance,
        PathPrefix prefix,
        ValidationState state)
    {
        var result = await validator.ValidateAsync(instance, state.CancellationToken).ConfigureAwait(false);
        state.AddErrors(prefix, result);
    }
}
