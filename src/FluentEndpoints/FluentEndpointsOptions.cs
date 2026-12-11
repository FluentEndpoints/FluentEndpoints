namespace FluentEndpoints;

/// <summary>Application-wide settings of FluentEndpoints, configured through the options pattern.</summary>
public sealed class FluentEndpointsOptions
{
    /// <summary>
    /// Whether a 400 response carries the detailed message of a value or JSON binding error, or a generic text that
    /// shows neither the input nor .NET type names. Unless set, it is <see langword="true"/> only in the Development
    /// environment.
    /// </summary>
    /// <remarks>
    /// A JSON error keeps its JSON path as the key, which can hold any property name or dictionary key the client sent.
    /// </remarks>
    public bool IncludeBindingErrorDetails
    {
        get;
        set
        {
            field = value;
            IsBindingErrorDetailsSet = true;
        }
    }

    internal bool IsBindingErrorDetailsSet { get; private set; }

    /// <summary>
    /// Whether a 400 response carries <c>errorCodes</c> next to <c>errors</c>, one code per message: the validator's
    /// error code, <c>Required</c>, <c>Invalid</c> or <c>Json</c>, and <see langword="null"/> for a message without
    /// one. The default is <see langword="true"/>.
    /// </summary>
    public bool IncludeErrorCodes { get; set; } = true;

    /// <summary>
    /// The most messages one 400 response lists; a cut list ends with a marker entry. The default is 200;
    /// <see cref="int.MaxValue"/> turns the cap off.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxValidationErrors
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 200;

    /// <summary>
    /// The most levels of nested objects that validation of one parameter walks; past it, validation of that parameter
    /// ends with one entry. The default is 64.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxValidationDepth
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 64;

    /// <summary>
    /// The most objects that validation of one parameter visits; every collection item and every descent into a nested
    /// object counts. Past it, validation of that parameter ends with one entry. The default is 100,000.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public int MaxValidatedObjects
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 100_000;
}
