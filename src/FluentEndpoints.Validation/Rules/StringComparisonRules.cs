using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>Rules that compare a string ordinally with a limit or with another member.</summary>
public static class StringComparisonRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Fails unless the value is ordinally greater than <paramref name="limit"/>.</summary>
        public IRuleOptions<T, string> GreaterThan(string limit) => rule
            .Must(value => string.CompareOrdinal(value, limit) > 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(limit, null, ExclusiveMinimum: true));

        /// <summary>Fails unless the value is ordinally greater than or equal to <paramref name="limit"/>.</summary>
        public IRuleOptions<T, string> GreaterThanOrEqualTo(string limit) => rule
            .Must(value => string.CompareOrdinal(value, limit) >= 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than or equal to {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(limit, null));

        /// <summary>Fails unless the value is ordinally less than <paramref name="limit"/>.</summary>
        public IRuleOptions<T, string> LessThan(string limit) => rule
            .Must(value => string.CompareOrdinal(value, limit) < 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(null, limit, ExclusiveMaximum: true));

        /// <summary>Fails unless the value is ordinally less than or equal to <paramref name="limit"/>.</summary>
        public IRuleOptions<T, string> LessThanOrEqualTo(string limit) => rule
            .Must(value => string.CompareOrdinal(value, limit) <= 0)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than or equal to {limit}.")
            .WithDefaultErrorCode()
            .WithMetadata(new RangeMetadata(null, limit));

        /// <summary>
        /// Fails unless the value is ordinally between <paramref name="from"/> and <paramref name="to"/>, both
        /// included.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="to"/> is below <paramref name="from"/>.
        /// </exception>
        public IRuleOptions<T, string> InclusiveBetween(string from, string to)
        {
            ThrowIfReversed(from, to);
            return rule
                .Must(value => string.CompareOrdinal(value, from) >= 0 && string.CompareOrdinal(value, to) <= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between {from} and {to}.")
                .WithDefaultErrorCode()
                .WithMetadata(new RangeMetadata(from, to));
        }

        /// <summary>
        /// Fails unless the value is ordinally between <paramref name="from"/> and <paramref name="to"/>, both
        /// excluded.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="to"/> is below <paramref name="from"/>.
        /// </exception>
        public IRuleOptions<T, string> ExclusiveBetween(string from, string to)
        {
            ThrowIfReversed(from, to);
            return rule
                .Must(value => string.CompareOrdinal(value, from) > 0 && string.CompareOrdinal(value, to) < 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between {from} and {to} (exclusive).")
                .WithDefaultErrorCode()
                .WithMetadata(new RangeMetadata(from, to, ExclusiveMinimum: true, ExclusiveMaximum: true));
        }

        /// <summary>
        /// Fails unless the value is ordinally greater than the member that <paramref name="other"/> returns; passes
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.First</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, string> GreaterThan(
            Func<T, string?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) =>
                    other(context.Instance) is not { } bound || string.CompareOrdinal(value, bound) > 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is ordinally greater than or equal to the member that <paramref name="other"/>
        /// returns; passes when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.First</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, string> GreaterThanOrEqualTo(
            Func<T, string?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) =>
                    other(context.Instance) is not { } bound || string.CompareOrdinal(value, bound) >= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be greater than or equal to '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is ordinally less than the member that <paramref name="other"/> returns; passes
        /// when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Last</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, string> LessThan(
            Func<T, string?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) =>
                    other(context.Instance) is not { } bound || string.CompareOrdinal(value, bound) < 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is ordinally less than or equal to the member that <paramref name="other"/> returns;
        /// passes when that member is <see langword="null"/>.
        /// </summary>
        /// <param name="other">Returns its parameter or one member of it, such as <c>x => x.Last</c>.</param>
        /// <param name="otherExpression">Supplied by the compiler; do not pass it.</param>
        /// <exception cref="ArgumentException">
        /// <paramref name="other"/> is not a lambda that returns its parameter or one member of it.
        /// </exception>
        public IRuleOptions<T, string> LessThanOrEqualTo(
            Func<T, string?> other,
            [CallerArgumentExpression(nameof(other))] string? otherExpression = null)
        {
            var limit = DisplayName.ForComparand<T>(other, otherExpression);
            return rule
                .Must((value, context) =>
                    other(context.Instance) is not { } bound || string.CompareOrdinal(value, bound) <= 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be less than or equal to '{limit}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is ordinally between the members that <paramref name="fromSelector"/> and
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
        public IRuleOptions<T, string> InclusiveBetween(
            Func<T, string?> fromSelector,
            Func<T, string?> toSelector,
            [CallerArgumentExpression(nameof(fromSelector))] string? fromExpression = null,
            [CallerArgumentExpression(nameof(toSelector))] string? toExpression = null)
        {
            var from = DisplayName.ForComparand<T>(fromSelector, fromExpression);
            var to = DisplayName.ForComparand<T>(toSelector, toExpression);
            return rule
                .Must((value, context) =>
                    (fromSelector(context.Instance) is not { } lower || string.CompareOrdinal(value, lower) >= 0)
                    && (toSelector(context.Instance) is not { } upper || string.CompareOrdinal(value, upper) <= 0))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between '{from}' and '{to}'.")
                .WithDefaultErrorCode();
        }

        /// <summary>
        /// Fails unless the value is ordinally between the members that <paramref name="fromSelector"/> and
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
        public IRuleOptions<T, string> ExclusiveBetween(
            Func<T, string?> fromSelector,
            Func<T, string?> toSelector,
            [CallerArgumentExpression(nameof(fromSelector))] string? fromExpression = null,
            [CallerArgumentExpression(nameof(toSelector))] string? toExpression = null)
        {
            var from = DisplayName.ForComparand<T>(fromSelector, fromExpression);
            var to = DisplayName.ForComparand<T>(toSelector, toExpression);
            return rule
                .Must((value, context) =>
                    (fromSelector(context.Instance) is not { } lower || string.CompareOrdinal(value, lower) > 0)
                    && (toSelector(context.Instance) is not { } upper || string.CompareOrdinal(value, upper) < 0))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between '{from}' and '{to}' (exclusive).")
                .WithDefaultErrorCode();
        }
    }

    private static void ThrowIfReversed(string from, string to)
    {
        if (string.CompareOrdinal(to, from) < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(to),
                to,
                $"to ('{to}') must be greater than or equal to '{from}'.");
        }
    }
}
