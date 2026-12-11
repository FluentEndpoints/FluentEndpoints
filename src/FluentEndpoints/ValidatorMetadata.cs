namespace FluentEndpoints;

/// <summary>Endpoint metadata that records the validator chosen with <c>AddValidation</c>.</summary>
public sealed class ValidatorMetadata(Type validatorType)
{
    /// <summary>The validator class chosen for the endpoint.</summary>
    public Type ValidatorType { get; } = validatorType ?? throw new ArgumentNullException(nameof(validatorType));
}
