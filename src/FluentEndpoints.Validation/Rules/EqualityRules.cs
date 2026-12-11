using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>Rules that compare a value for equality with a given value or with another member.</summary>
public static class EqualityRules
{
    extension<T, TValue>(IRuleBuilder<T, TValue> rule)
    {
        /// <summary>Fails unless the value equals <paramref name="value"/> under the default comparer.</summary>
        public IRuleOptions<T, TValue> Equal(TValue value) => rule.Equal(value, null);

        /// <summary>
        /// Fails unless the value equals <paramref name="value"/> under <paramref name="comparer"/>, or the default
        /// comparer when it is <see langword="null"/>.
        /// </summary>
        public IRuleOptions<T, TValue> Equal(TValue value, IEqualityComparer<TValue>? comparer)
        {
            var equality = comparer ?? EqualityComparer<TValue>.Default;
            return rule.Must(actual => equality.Equals(actual, value))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be equal to '{value}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>Fails when the value equals <paramref name="value"/> under the default comparer.</summary>
        public IRuleOptions<T, TValue> NotEqual(TValue value) => rule.NotEqual(value, null);

        /// <summary>
        /// Fails when the value equals <paramref name="value"/> under <paramref name="comparer"/>, or the default
        /// comparer when it is <see langword="null"/>.
        /// </summary>
        public IRuleOptions<T, TValue> NotEqual(TValue value, IEqualityComparer<TValue>? comparer)
        {
            var equality = comparer ?? EqualityComparer<TValue>.Default;
            return rule.Must(actual => !equality.Equals(actual, value))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must not be equal to '{value}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value equals the member that <paramref name="other"/> returns; under the default comparer,
        /// fails when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Password</c>.</param>
        /// <param name="comparer"><see langword="null"/> for the default comparer.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TValue> Equal(
            Func<T, TValue?> other,
            IEqualityComparer<TValue>? comparer = null,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var equality = comparer ?? EqualityComparer<TValue>.Default;
            var value = DisplayName.ForComparand<T>(other, otherExpression);
            return rule.Must((actual, context) => equality.Equals(actual, other(context.Instance)))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be equal to '{value}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails when the value equals the member that <paramref name="other"/> returns; under the default comparer,
        /// passes when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Password</c>.</param>
        /// <param name="comparer"><see langword="null"/> for the default comparer.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TValue> NotEqual(
            Func<T, TValue?> other,
            IEqualityComparer<TValue>? comparer = null,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var equality = comparer ?? EqualityComparer<TValue>.Default;
            var value = DisplayName.ForComparand<T>(other, otherExpression);
            return rule.Must((actual, context) => !equality.Equals(actual, other(context.Instance)))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must not be equal to '{value}'.")
                .WithDefaultErrorCode();
        }
    }
}
