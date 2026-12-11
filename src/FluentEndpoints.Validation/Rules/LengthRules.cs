using System.Collections.Immutable;

namespace FluentEndpoints.Validation;

/// <summary>
/// Rules for the length of a string or the item count of a collection. A <see langword="null"/> value and a
/// <see langword="default"/> array pass; <c>NotEmpty</c> reports them.
/// </summary>
public static class LengthRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Fails when there are fewer than <paramref name="min"/> characters in the string.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="min"/> is negative.</exception>
        public IRuleOptions<T, string> MinLength(int min)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            return rule
                .Must(value => value.Length >= min)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be at least {min} characters long.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, null));
        }

        /// <summary>Fails when there are more than <paramref name="max"/> characters in the string.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative.</exception>
        public IRuleOptions<T, string> MaxLength(int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(max);
            return rule
                .Must(value => value.Length <= max)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be at most {max} characters long.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(null, max));
        }

        /// <summary>
        /// Fails unless there are between <paramref name="min"/> and <paramref name="max"/> characters in the string.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="min"/> is negative, or <paramref name="max"/> is below it.
        /// </exception>
        public IRuleOptions<T, string> Length(int min, int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            ArgumentOutOfRangeException.ThrowIfLessThan(max, min);
            return rule
                .Must(value => value.Length >= min && value.Length <= max)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be between {min} and {max} characters long.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, max));
        }
    }

    extension<T, TItem>(IRuleBuilder<T, IEnumerable<TItem>> rule)
    {
        /// <summary>Fails when there are fewer than <paramref name="min"/> items in the sequence.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="min"/> is negative.</exception>
        public IRuleOptions<T, IEnumerable<TItem>> MinLength(int min)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            return rule
                .Must(value => CountAtMost(value, min) >= min)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain at least {min} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, null));
        }

        /// <summary>Fails when there are more than <paramref name="max"/> items in the sequence.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative.</exception>
        public IRuleOptions<T, IEnumerable<TItem>> MaxLength(int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(max);
            return rule
                .Must(value => CountAtMost(value, max + 1L) <= max)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain at most {max} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(null, max));
        }

        /// <summary>
        /// Fails unless there are between <paramref name="min"/> and <paramref name="max"/> items in the sequence.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="min"/> is negative, or <paramref name="max"/> is below it.
        /// </exception>
        public IRuleOptions<T, IEnumerable<TItem>> Length(int min, int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            ArgumentOutOfRangeException.ThrowIfLessThan(max, min);
            return rule
                .Must(value => CountAtMost(value, max + 1L) is var count && count >= min && count <= max)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain between {min} and {max} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, max));
        }
    }

    extension<T, TItem>(IRuleBuilder<T, ImmutableArray<TItem>> rule)
    {
        /// <summary>Fails when there are fewer than <paramref name="min"/> items in the array.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="min"/> is negative.</exception>
        public IRuleOptions<T, ImmutableArray<TItem>> MinLength(int min)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            return rule
                .Must(value => value.IsDefault || value.Length >= min)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain at least {min} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, null));
        }

        /// <summary>Fails when there are more than <paramref name="max"/> items in the array.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative.</exception>
        public IRuleOptions<T, ImmutableArray<TItem>> MaxLength(int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(max);
            return rule
                .Must(value => value.IsDefault || value.Length <= max)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain at most {max} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(null, max));
        }

        /// <summary>
        /// Fails unless there are between <paramref name="min"/> and <paramref name="max"/> items in the array.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="min"/> is negative, or <paramref name="max"/> is below it.
        /// </exception>
        public IRuleOptions<T, ImmutableArray<TItem>> Length(int min, int max)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(min);
            ArgumentOutOfRangeException.ThrowIfLessThan(max, min);
            return rule
                .Must(value => value.IsDefault || (value.Length >= min && value.Length <= max))
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must contain between {min} and {max} items.")
                .WithDefaultErrorCode()
                .WithMetadata(new LengthMetadata(min, max));
        }
    }

    private static int CountAtMost<TItem>(IEnumerable<TItem> items, long limit)
    {
        if (items.TryGetNonEnumeratedCount(out var count))
        {
            return count;
        }

        using var enumerator = items.GetEnumerator();
        while (count < limit && enumerator.MoveNext())
        {
            count++;
        }

        return count;
    }
}
