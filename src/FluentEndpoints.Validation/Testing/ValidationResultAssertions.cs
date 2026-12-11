namespace FluentEndpoints.Validation.Testing;

/// <summary>Assertions on a <see cref="ValidationResult"/> that work with any test framework.</summary>
public static class ValidationResultAssertions
{
    extension(ValidationResult result)
    {
        /// <summary>
        /// Asserts that the result has an error at <paramref name="path"/>, with <paramref name="errorCode"/> unless it
        /// is <see langword="null"/>. The path must match exactly: an error at <c>Home.City</c> does not satisfy
        /// <c>Home</c>.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// The result or <paramref name="path"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ValidationAssertionException">
        /// No error matches; the message lists the errors the result has.
        /// </exception>
        public void ShouldHaveError(string path, string? errorCode = null)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(path);
            if (result.Errors.Any(error => error.Path == path && (errorCode is null || error.ErrorCode == errorCode)))
            {
                return;
            }

            throw new ValidationAssertionException(
                errorCode is null
                    ? $"Expected an error at '{path}', but {Describe(result)}"
                    : $"Expected an error at '{path}' with code '{errorCode}', but {Describe(result)}");
        }

        /// <summary>
        /// Asserts that the result has no error at <paramref name="path"/>. Errors of nested members do not count: a
        /// failure at <c>Home.City</c> does not fail <c>Home</c>.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// The result or <paramref name="path"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ValidationAssertionException">
        /// An error exists at the path; the message lists the errors the result has.
        /// </exception>
        public void ShouldNotHaveErrorFor(string path)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(path);
            if (result.Errors.All(error => error.Path != path))
            {
                return;
            }

            throw new ValidationAssertionException($"Expected no error at '{path}', but {Describe(result)}");
        }
    }

    private static string Describe(ValidationResult result)
    {
        if (result.IsValid)
        {
            return "the result has no errors.";
        }

        return "the result has:\n" + string.Join(
            "\n",
            result.Errors.Select(error => error.ErrorCode is null
                ? $"{error.Path}: {error.Message}"
                : $"{error.Path}: {error.Message} ({error.ErrorCode})"));
    }
}
