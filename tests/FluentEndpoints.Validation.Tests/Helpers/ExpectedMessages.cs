namespace FluentEndpoints.Validation.Tests.Helpers;

internal static class ExpectedMessages
{
    public const string Frozen =
        "A validator cannot change after it has run or been described; declare its rules in the constructor.";

    public static string NestedTooDeep(Type validator) =>
        $"'{validator}' would run more than 32 validators deep on the same object. A validator must not include " +
        "itself or be nested in itself at 'x => x', directly or through other validators.";
}
