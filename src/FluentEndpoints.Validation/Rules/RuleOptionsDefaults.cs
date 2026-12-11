using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal static class RuleOptionsDefaults
{
    extension<T, TProperty>(IRuleOptions<T, TProperty> rule)
    {
        public IRuleOptions<T, TProperty> WithDefaultErrorCode([CallerMemberName] string errorCode = "") =>
            rule.WithErrorCode(errorCode);
    }
}
