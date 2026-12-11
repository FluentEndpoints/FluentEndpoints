using System.Collections.ObjectModel;

namespace FluentEndpoints.Validation;

/// <summary>One failure.</summary>
/// <param name="Path">The path of the member, such as <c>Items[0].Price</c>; empty for the object itself.</param>
/// <param name="Message">The message.</param>
/// <param name="ErrorCode">The error code, or <see langword="null"/> when the rule has none.</param>
public sealed record ValidationError(string Path, string Message, string? ErrorCode = null);

/// <summary>The outcome of a validation call.</summary>
public sealed class ValidationResult
{
    /// <summary>Creates a result from a list of failures.</summary>
    public ValidationResult(IEnumerable<ValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = [.. errors];
    }

    private ValidationResult(ReadOnlyCollection<ValidationError> errors) => Errors = errors;

    /// <summary>A result without failures.</summary>
    public static ValidationResult Success { get; } = new([]);

    /// <summary><see langword="true"/> when there are no failures.</summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>The failures, in the order they happened.</summary>
    public IReadOnlyList<ValidationError> Errors { get; }

    /// <summary>
    /// Groups the messages by path, in the shape of an ASP.NET validation problem. The empty key holds object-level
    /// failures.
    /// </summary>
    /// <returns>The messages of each path, in the order they happened.</returns>
    public Dictionary<string, string[]> ToDictionary() =>
        Errors
            .GroupBy(error => error.Path)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray());

    internal static ValidationResult Wrap(List<ValidationError> errors) => new(errors.AsReadOnly());
}
