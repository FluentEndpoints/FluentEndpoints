namespace FluentEndpoints.Validation;

/// <summary>Describes what a rule checks, for tools such as an OpenAPI generator.</summary>
public interface IRuleMetadata;

/// <summary>The value is required.</summary>
public sealed record RequiredMetadata : IRuleMetadata;

/// <summary>The length of a string or the item count of a collection is bounded.</summary>
/// <param name="Minimum">The smallest length, or <see langword="null"/> when there is no lower bound.</param>
/// <param name="Maximum">The largest length, or <see langword="null"/> when there is no upper bound.</param>
public sealed record LengthMetadata(int? Minimum, int? Maximum) : IRuleMetadata;

/// <summary>The value is bounded by a range.</summary>
/// <param name="Minimum">The lower bound, or <see langword="null"/> when there is none.</param>
/// <param name="Maximum">The upper bound, or <see langword="null"/> when there is none.</param>
/// <param name="ExclusiveMinimum">Whether the lower bound itself is not allowed.</param>
/// <param name="ExclusiveMaximum">Whether the upper bound itself is not allowed.</param>
public sealed record RangeMetadata(
    object? Minimum,
    object? Maximum,
    bool ExclusiveMinimum = false,
    bool ExclusiveMaximum = false) : IRuleMetadata;

/// <summary>The string must match a regular expression.</summary>
/// <param name="Pattern">The regular expression.</param>
public sealed record PatternMetadata(string Pattern) : IRuleMetadata;

/// <summary>The string has a named format, such as <c>email</c>.</summary>
/// <param name="Format">The name of the format.</param>
public sealed record FormatMetadata(string Format) : IRuleMetadata;
