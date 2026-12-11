namespace FluentEndpoints.Validation;

internal static class SharedValidator<TValidator> where TValidator : new()
{
    public static readonly TValidator Instance = new();
}
