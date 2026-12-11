using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// Rules that compare a value with a limit or with another member of the same object.
/// </summary>
public static class ComparisonRules
{
    extension<T, TValue>(IRuleBuilder<T, TValue> rule) where TValue : IComparable<TValue>
    {
        /// <summary>Fails unless the value is greater than <paramref name="limit"/>.</summary>
        public IRuleOptions<T, TValue> GreaterThan(TValue limit) => rule
            .Must(value => value.CompareTo(limit) > 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(limit, null, ExclusiveMinimum: true));

        /// <summary>Fails unless the value is greater than or equal to <paramref name="limit"/>.</summary>
        public IRuleOptions<T, TValue> GreaterThanOrEqualTo(TValue limit) => rule
            .Must(value => value.CompareTo(limit) >= 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than or equal to {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(limit, null));

        /// <summary>Fails unless the value is less than <paramref name="limit"/>.</summary>
        public IRuleOptions<T, TValue> LessThan(TValue limit) => rule
            .Must(value => value.CompareTo(limit) < 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(null, limit, ExclusiveMaximum: true));

        /// <summary>Fails unless the value is less than or equal to <paramref name="limit"/>.</summary>
        public IRuleOptions<T, TValue> LessThanOrEqualTo(TValue limit) => rule
            .Must(value => value.CompareTo(limit) <= 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than or equal to {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(null, limit));

        /// <summary>
        /// Fails unless the value is between <paramref name="from"/> and <paramref name="to"/>, both included.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="to"/> is below <paramref name="from"/>.
        /// </exception>
        public IRuleOptions<T, TValue> InclusiveBetween(TValue from, TValue to)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(to, from);
            return rule
                .Must(value => value.CompareTo(from) >= 0 && value.CompareTo(to) <= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between {from} and {to}.")
                .WithDefaultErrorCode()
                .WithMetadata(new RangeMetadata(from, to));
        }

        /// <summary>
        /// Fails unless the value is between <paramref name="from"/> and <paramref name="to"/>, both excluded.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="to"/> is below <paramref name="from"/>.
        /// </exception>
        public IRuleOptions<T, TValue> ExclusiveBetween(TValue from, TValue to)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(to, from);
            return rule
                .Must(value => value.CompareTo(from) > 0 && value.CompareTo(to) < 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between {from} and {to} (exclusive).")
                .WithDefaultErrorCode()
                .WithMetadata(new RangeMetadata(from, to, ExclusiveMinimum: true, ExclusiveMaximum: true));
        }

        /// <summary>
        /// Fails unless the value is greater than the member that <paramref name="other"/> returns; passes when that
        /// member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Start</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, TValue> GreaterThan(
            Func<T, TValue?> other,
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
        public IRuleOptions<T, TValue> GreaterThanOrEqualTo(
            Func<T, TValue?> other,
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
        public IRuleOptions<T, TValue> LessThan(
            Func<T, TValue?> other,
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
        public IRuleOptions<T, TValue> LessThanOrEqualTo(
            Func<T, TValue?> other,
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
        public IRuleOptions<T, TValue> InclusiveBetween(
            Func<T, TValue?> fromSelector,
            Func<T, TValue?> toSelector,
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
        public IRuleOptions<T, TValue> ExclusiveBetween(
            Func<T, TValue?> fromSelector,
            Func<T, TValue?> toSelector,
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
