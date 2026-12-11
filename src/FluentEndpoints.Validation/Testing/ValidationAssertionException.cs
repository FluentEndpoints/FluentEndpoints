namespace FluentEndpoints.Validation.Testing;

/// <summary>
/// Thrown when an assertion of <see cref="ValidationResultAssertions"/> fails; every test framework reports it as a
/// failed test.
/// </summary>
public sealed class ValidationAssertionException(string message) : Exception(message);
