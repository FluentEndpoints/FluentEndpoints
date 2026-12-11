namespace FluentEndpoints.Validation;

/// <summary>
/// Returned by the block form of <see cref="Validator{T}.When(Func{T,bool},Action{IValidationRules{T}})"/>: declares
/// the rules that run when the condition is not met.
/// </summary>
public interface IConditionBuilder<T>
{
    /// <summary>Declares rules that run only when the condition of the block is <see langword="false"/>.</summary>
    /// <param name="rules">Declares the rules through its parameter, not through the validator.</param>
    /// <remarks>The condition runs once per chain.</remarks>
    void Otherwise(Action<IValidationRules<T>> rules);
}
