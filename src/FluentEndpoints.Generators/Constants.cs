using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators;

internal static class Constants
{
    public const string ToolName = "FluentEndpoints.Generators";

    public const string IEndpoint = "FluentEndpoints.IEndpoint";

    public const string HandleMethodName = "Handle";

    public static readonly string Version = typeof(Constants).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    public static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
}
