namespace FluentEndpoints.Validation;

/// <summary>Rules for numbers.</summary>
public static class NumberRules
{
    extension<T>(IRuleBuilder<T, decimal> rule)
    {
        /// <summary>
        /// Fails unless the value fits a SQL <c>decimal(precision, scale)</c> column: at most <paramref name="scale"/>
        /// digits after the decimal point, and at most <paramref name="precision"/> minus <paramref name="scale"/>
        /// before it.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="precision"/> is not positive, or <paramref name="scale"/> is negative or greater than
        /// <paramref name="precision"/>.
        /// </exception>
        /// <remarks>
        /// Digits after the point count as written, so <c>1.500</c> has three, unless
        /// <paramref name="ignoreTrailingZeros"/> is <see langword="true"/>.
        /// </remarks>
        public IRuleOptions<T, decimal> PrecisionScale(
            int precision,
            int scale,
            bool ignoreTrailingZeros = false) => rule
            .Must(new Digits(precision, scale, ignoreTrailingZeros).Fit)
            .WithDefaultMessage(ctx =>
                $"'{ctx.PropertyName}' must have at most {precision} digits, with allowance for {scale} decimals.")
            .WithDefaultErrorCode();
    }

    private sealed class Digits
    {
        private readonly int _scale;
        private readonly bool _ignoreTrailingZeros;
        private readonly decimal _integerMaximum;

        public Digits(int precision, int scale, bool ignoreTrailingZeros)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(precision);
            ArgumentOutOfRangeException.ThrowIfNegative(scale);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(scale, precision);
            _scale = scale;
            _ignoreTrailingZeros = ignoreTrailingZeros;
            _integerMaximum = precision - scale > 28
                ? decimal.MaxValue
                : Enumerable.Range(0, precision - scale).Aggregate(0m, static (maximum, _) => (maximum * 10) + 9);
        }

        public bool Fit(decimal value) =>
            (value.Scale <= _scale || (_ignoreTrailingZeros && decimal.Round(value, _scale) == value))
            && decimal.Truncate(decimal.Abs(value)) <= _integerMaximum;
    }
}
