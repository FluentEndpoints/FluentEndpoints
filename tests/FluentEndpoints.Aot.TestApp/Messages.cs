using FluentEndpoints.Validation;

namespace FluentEndpoints.Aot.TestApp;

sealed class Messages : IValidationMessageProvider
{
    public string? GetMessage(string errorCode)
        => errorCode == "GreaterThan" ? "'{PropertyName}' must exceed {limit:N1}." : null;
}
