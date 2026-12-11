using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal sealed class NestedValidatorComponent<T, TValue>(Func<IValidator<TValue>> resolve) : RuleComponent<T, TValue>
{
    public override ValueTask ValidateAsync(TValue value, RuleContext<T> context) =>
        ValidateNestedAsync(resolve(), value, context);

    public static ValueTask ValidateNestedAsync(IValidator<TValue> validator, TValue value, RuleContext<T> context)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (!context.CanDescendInto(typeof(TValue).IsValueType ? null : value))
        {
            return ValueTask.CompletedTask;
        }

        return validator is IRuleNode<TValue> rules
            ? rules.ValidateAsync(value, context.Enter(validator), context.State)
            : ValidateForeignAsync(validator, value, context);
    }

    private static async ValueTask ValidateForeignAsync(
        IValidator<TValue> validator,
        TValue value,
        RuleContext<T> context)
    {
        var state = context.State;
        var result = await validator.ValidateAsync(value, state.CancellationToken).ConfigureAwait(false);
        state.AddErrors(context.Descend(), result);
    }
}
