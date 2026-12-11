namespace FluentEndpoints.Validation;

/// <summary>
/// Supplies the messages of failed rules by error code, for example translated for
/// <see cref="System.Globalization.CultureInfo.CurrentUICulture"/>.
/// </summary>
/// <remarks>
/// The validator resolves it from the services a rule runs with, on each failure of a rule that has an error code and
/// no <c>WithMessage</c> that applies. Its message replaces the rule's default message.
/// </remarks>
public interface IValidationMessageProvider
{
    /// <summary>Gets the message for an error code.</summary>
    /// <param name="errorCode">The error code of the failed rule, such as <c>NotEmpty</c>.</param>
    /// <returns>
    /// The message, with placeholders as in <see cref="IRuleOptions{T, TProperty}.WithMessage(string)"/>, or
    /// <see langword="null"/> to keep the default message.
    /// </returns>
    string? GetMessage(string errorCode);
}
