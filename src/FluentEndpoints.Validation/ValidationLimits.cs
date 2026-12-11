using System.ComponentModel;

namespace FluentEndpoints.Validation;

/// <summary>Bounds the work of one validation call, against a hostile or oversized object.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ValidationLimits
{
    internal static ValidationLimits None { get; } = new();

    /// <summary>
    /// The most failures a call collects; when it is reached, the call stops running rules. The default is
    /// <see cref="int.MaxValue"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxErrors
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = int.MaxValue;

    /// <summary>
    /// The most levels of nested objects below the validated object that a call walks. Past it, the call adds one
    /// failure at the empty path and ends. The default is <see cref="int.MaxValue"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxDepth
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = int.MaxValue;

    /// <summary>
    /// The most objects a call visits; every collection item and every descent into a nested object counts. Past it,
    /// the call adds one failure at the empty path and ends. The default is <see cref="int.MaxValue"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxObjects
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = int.MaxValue;
}
