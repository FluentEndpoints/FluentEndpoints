using System.Collections.Frozen;

namespace FluentEndpoints.Validation;

/// <summary>Rules for enum values.</summary>
public static class EnumRules
{
    extension<T, TEnum>(IRuleBuilder<T, TEnum> rule) where TEnum : struct, Enum
    {
        /// <summary>
        /// Fails unless the value is a declared member of the enum; for an enum with <see cref="FlagsAttribute"/>, any
        /// combination of declared flags.
        /// </summary>
        public IRuleOptions<T, TEnum> IsInEnum() =>
            rule.Must(static value => EnumValues<TEnum>.IsValid(value))
                .WithDefaultMessage(static ctx =>
                {
                    var enumName = typeof(TEnum).Name;
                    return $"'{ctx.PropertyName}' must be a defined {enumName} value.";
                })
                .WithDefaultErrorCode();
    }

    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>
        /// Fails unless the string is the name of a declared member of <paramref name="enumType"/>; numeric text and
        /// combinations of names fail.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="enumType"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="enumType"/> is not an enum type.</exception>
        public IRuleOptions<T, string> IsEnumName(Type enumType, bool ignoreCase = false)
        {
            var names = Enum.GetNames(enumType)
                .ToFrozenSet(ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            return rule.Must(names.Contains)
                .WithDefaultMessage(ctx =>
                {
                    var enumName = enumType.Name;
                    return $"'{ctx.PropertyName}' must be a defined {enumName} name.";
                })
                .WithDefaultErrorCode();
        }
    }
}
