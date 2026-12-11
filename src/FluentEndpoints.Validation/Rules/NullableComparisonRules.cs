using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// Rules that compare a value with a nullable value-type member of the same object.
/// </summary>
public static class NullableComparisonRules
{
    extension<T, TStruct>(IRuleBuilder<T, TStruct> rule) where TStruct : struct, IComparable<TStruct>
    {
        /// <summary>
        /// Fails unless the value is greater than the member that <paramref name="other"/> returns; passes when that
        /// member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Start</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> GreaterThan(
            Func<T, TStruct?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) => other(context.Instance) is not { } bound || value.CompareTo(bound) > 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is greater than or equal to the member that <paramref name="other"/> returns; passes
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Start</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> GreaterThanOrEqualTo(
            Func<T, TStruct?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) => other(context.Instance) is not { } bound || value.CompareTo(bound) >= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than or equal to '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is less than the member that <paramref name="other"/> returns; passes when that
        /// member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.End</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> LessThan(
            Func<T, TStruct?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) => other(context.Instance) is not { } bound || value.CompareTo(bound) < 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is less than or equal to the member that <paramref name="other"/> returns; passes
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.End</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> LessThanOrEqualTo(
            Func<T, TStruct?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) => other(context.Instance) is not { } bound || value.CompareTo(bound) <= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than or equal to '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is between the members that <paramref name="fromSelector"/> and
        /// <paramref name="toSelector"/> return, both included. A <see langword="null"/> bound is not checked;
        /// reversed bounds fail the value.
        /// </summary>
        /// <param name="fromSelector">Returns the member that is the lower bound, such as <c>x => x.Min</c>.</param>
        /// <param name="toSelector">Returns the member that is the upper bound, such as <c>x => x.Max</c>.</param>
        /// <param name="fromExpression">Supplied by the compiler; do not pass it.</param>
        /// <param name="toExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="fromSelector"/> or <paramref name="toSelector"/> is not a lambda that returns its
        /// parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> InclusiveBetween(
            Func<T, TStruct?> fromSelector,
            Func<T, TStruct?> toSelector,
            [CallerArgumentExpression(nameof(fromSelector))] string? fromExpression = null,
            [CallerArgumentExpression(nameof(toSelector))] string? toExpression = null)
        {
            var from = DisplayName.ForComparand<T>(fromSelector, fromExpression);
            var to = DisplayName.ForComparand<T>(toSelector, toExpression);
            return rule
                .Must((value, context) =>
                    (fromSelector(context.Instance) is not { } lower || value.CompareTo(lower) >= 0)
                    && (toSelector(context.Instance) is not { } upper || value.CompareTo(upper) <= 0))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between '{from}' and '{to}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is between the members that <paramref name="fromSelector"/> and
        /// <paramref name="toSelector"/> return, both excluded. A <see langword="null"/> bound is not checked;
        /// reversed bounds fail the value.
        /// </summary>
        /// <param name="fromSelector">Returns the member that is the lower bound, such as <c>x => x.Min</c>.</param>
        /// <param name="toSelector">Returns the member that is the upper bound, such as <c>x => x.Max</c>.</param>
        /// <param name="fromExpression">Supplied by the compiler; do not pass it.</param>
        /// <param name="toExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="fromSelector"/> or <paramref name="toSelector"/> is not a lambda that returns its
        /// parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TStruct> ExclusiveBetween(
            Func<T, TStruct?> fromSelector,
            Func<T, TStruct?> toSelector,
            [CallerArgumentExpression(nameof(fromSelector))] string? fromExpression = null,
            [CallerArgumentExpression(nameof(toSelector))] string? toExpression = null)
        {
            var from = DisplayName.ForComparand<T>(fromSelector, fromExpression);
            var to = DisplayName.ForComparand<T>(toSelector, toExpression);
            return rule
                .Must((value, context) =>
                    (fromSelector(context.Instance) is not { } lower || value.CompareTo(lower) > 0)
                    && (toSelector(context.Instance) is not { } upper || value.CompareTo(upper) < 0))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between '{from}' and '{to}' (exclusive).")
                .WithDefaultErrorCode();
        }
    }
}
