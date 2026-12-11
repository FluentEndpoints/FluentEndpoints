using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// Rules that compare a value for equality with a nullable value-type member of the same object.
/// </summary>
public static class NullableEqualityRules
{
    extension<T, TStruct>(IRuleBuilder<T, TStruct> rule) where TStruct : struct
    {
        /// <summary>
        /// Fails unless the value equals the nullable value-type member that <paramref name="other"/> returns; fails
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Expected</c>.</param>
        /// <param name="comparer"><see langword="null"/> for the default comparer.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> Equal(
            Func<T, TStruct?> other,
            IEqualityComparer<TStruct>? comparer = null,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var equality = comparer ?? EqualityComparer<TStruct>.Default;
            var value = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((actual, context) => other(context.Instance) is { } expected && equality.Equals(actual, expected))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be equal to '{value}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails when the value equals the nullable value-type member that <paramref name="other"/> returns; passes
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Previous</c>.</param>
        /// <param name="comparer"><see langword="null"/> for the default comparer.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> NotEqual(
            Func<T, TStruct?> other,
            IEqualityComparer<TStruct>? comparer = null,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var equality = comparer ?? EqualityComparer<TStruct>.Default;
            var value = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((actual, context) =>
                    other(context.Instance) is not { } unexpected || !equality.Equals(actual, unexpected))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must not be equal to '{value}'.")
                .WithDefaultErrorCode();
        }
    }
}
