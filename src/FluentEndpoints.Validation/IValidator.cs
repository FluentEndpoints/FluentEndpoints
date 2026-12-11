namespace FluentEndpoints.Validation;

/// <summary>Validates objects of one type.</summary>
public interface IValidator<in T>
{
    /// <summary>Validates an object.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="instance"/> is <see langword="null"/>.</exception>
    ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default);
}
