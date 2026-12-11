namespace FluentEndpoints.Validation;

internal sealed class ServiceBoundValidator<T>(Validator<T> validator, IServiceProvider services)
    : IValidator<T>, IRuleNode<T>
{
    public ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default) =>
        validator.ValidateAsync(instance, services, cancellationToken);

    ValueTask IRuleNode<T>.ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        state.Services is null
            ? ValidateWithServicesAsync(instance, prefix, state)
            : ((IRuleNode<T>)validator).ValidateAsync(instance, prefix, state);

    void IRuleNode<T>.Describe(List<RuleDescription> descriptions) => ((IRuleNode<T>)validator).Describe(descriptions);

    private async ValueTask ValidateWithServicesAsync(T instance, PathPrefix prefix, ValidationState state)
    {
        state.Services = services;
        try
        {
            await ((IRuleNode<T>)validator).ValidateAsync(instance, prefix, state).ConfigureAwait(false);
        }
        finally
        {
            state.Services = null;
        }
    }
}
