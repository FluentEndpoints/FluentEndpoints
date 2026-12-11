using System.Collections.Immutable;

namespace FluentEndpoints.Validation;

/// <summary>
/// Rules that check whether a value is present. <c>NotNull</c> and <c>NotEmpty</c> are the only rules that run on
/// <see langword="null"/>; <c>Null</c> and <c>Empty</c> skip it, so it passes them.
/// </summary>
public static class PresenceRules
{
    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule) where TProperty : class
    {
        /// <summary>Fails when the value is <see langword="null"/>.</summary>
        public IRuleOptions<T, TProperty> NotNull() =>
            ((IRuleChain<T, TProperty>)rule)
                .AddPresenceCheck(static _ => true)
                .WithDefaultMessage("'{PropertyName}' is required.")
                .WithDefaultErrorCode()
                .WithMetadata(new RequiredMetadata());

        /// <summary>Fails unless the value is <see langword="null"/>.</summary>
        public IRuleOptions<T, TProperty> Null() =>
            rule.Must(static _ => false)
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }

    extension<T, TProperty>(INullableRuleBuilder<T, TProperty> rule) where TProperty : struct
    {
        /// <summary>Fails when the nullable value-type member is <see langword="null"/>.</summary>
        /// <remarks>Only <c>StopOnFirstFailure</c>, <c>WithName</c> and <c>Where</c> may precede it.</remarks>
        public IRuleOptions<T, TProperty> NotNull() =>
            ((IRuleChain<T, TProperty>)rule)
                .AddPresenceCheck(static _ => true)
                .WithDefaultMessage("'{PropertyName}' is required.")
                .WithDefaultErrorCode()
                .WithMetadata(new RequiredMetadata());

        /// <summary>Fails unless the nullable value-type member is <see langword="null"/>.</summary>
        /// <remarks>Only <c>StopOnFirstFailure</c>, <c>WithName</c> and <c>Where</c> may precede it.</remarks>
        public IRuleOptions<T, TProperty> Null() =>
            rule.Must(static _ => false)
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }

    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule) where TProperty : struct
    {
        /// <summary>
        /// Fails when the value is the default value of its type, or when a nullable value-type member is
        /// <see langword="null"/>.
        /// </summary>
        public IRuleOptions<T, TProperty> NotEmpty()
        {
            var options = ((IRuleChain<T, TProperty>)rule)
                .AddPresenceCheck(static value => !EqualityComparer<TProperty>.Default.Equals(value, default))
                .WithDefaultMessage("'{PropertyName}' must not be empty.")
                .WithDefaultErrorCode();
            return rule is INullableRuleBuilder<T, TProperty> ? options.WithMetadata(new RequiredMetadata()) : options;
        }

        /// <summary>Fails unless the value is the default value of its type.</summary>
        public IRuleOptions<T, TProperty> Empty() =>
            rule.Must(static value => EqualityComparer<TProperty>.Default.Equals(value, default))
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }

    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Fails when the string is <see langword="null"/>, empty or white space.</summary>
        public IRuleOptions<T, string> NotEmpty() =>
            ((IRuleChain<T, string>)rule)
                .AddPresenceCheck(static value => !string.IsNullOrWhiteSpace(value))
                .WithDefaultMessage("'{PropertyName}' must not be empty.")
                .WithDefaultErrorCode()
                .WithMetadata(new RequiredMetadata())
                .WithMetadata(new LengthMetadata(1, null));

        /// <summary>Fails unless the string is <see langword="null"/>, empty or white space.</summary>
        public IRuleOptions<T, string> Empty() =>
            rule.Must(static value => string.IsNullOrWhiteSpace(value))
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }

    extension<T, TItem>(IRuleBuilder<T, ImmutableArray<TItem>> rule)
    {
        /// <summary>
        /// Fails when the array is <see langword="default"/> or has no items, or when a nullable array member is
        /// <see langword="null"/>.
        /// </summary>
        public IRuleOptions<T, ImmutableArray<TItem>> NotEmpty() =>
            ((IRuleChain<T, ImmutableArray<TItem>>)rule)
                .AddPresenceCheck(static value => !value.IsDefaultOrEmpty)
                .WithDefaultMessage("'{PropertyName}' must not be empty.")
                .WithDefaultErrorCode()
                .WithMetadata(new RequiredMetadata())
                .WithMetadata(new LengthMetadata(1, null));

        /// <summary>Fails unless the array is <see langword="default"/> or has no items.</summary>
        public IRuleOptions<T, ImmutableArray<TItem>> Empty() =>
            rule.Must(static value => value.IsDefaultOrEmpty)
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }

    extension<T, TItem>(IRuleBuilder<T, IEnumerable<TItem>> rule)
    {
        /// <summary>Fails when the sequence is <see langword="null"/> or has no items.</summary>
        public IRuleOptions<T, IEnumerable<TItem>> NotEmpty() =>
            ((IRuleChain<T, IEnumerable<TItem>>)rule)
                .AddPresenceCheck(static value => value.Any())
                .WithDefaultMessage("'{PropertyName}' must not be empty.")
                .WithDefaultErrorCode()
                .WithMetadata(new RequiredMetadata())
                .WithMetadata(new LengthMetadata(1, null));

        /// <summary>Fails unless the sequence is <see langword="null"/> or has no items.</summary>
        public IRuleOptions<T, IEnumerable<TItem>> Empty() =>
            rule.Must(static value => !value.Any())
                .WithDefaultMessage("'{PropertyName}' must be empty.")
                .WithDefaultErrorCode();
    }
}
