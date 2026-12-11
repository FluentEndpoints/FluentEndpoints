using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;

namespace FluentEndpoints.Validation.Analyzers.Tests.Helpers;

internal static class AnalyzerRunner
{
    public static readonly MetadataReference[] References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
    ];

    public static Task<IReadOnlyList<Diagnostic>> RunAsync(string source) => RunAsync(source, References);

    public static Task<IReadOnlyList<Diagnostic>> RunWithoutValidationAsync(string source)
        => RunAsync(
            source,
            [
                .. References.Where(reference =>
                    Path.GetFileName(reference.Display) != "FluentEndpoints.Validation.dll"),
            ]);

    private static async Task<IReadOnlyList<Diagnostic>> RunAsync(string source, MetadataReference[] references)
    {
        var compilation = CSharpCompilation.Create(
            "AnalyzerTests",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp14))],
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        return await compilation
            .WithAnalyzers(CreateAnalyzers())
            .GetAnalyzerDiagnosticsAsync();
    }

    public static ImmutableArray<DiagnosticAnalyzer> CreateAnalyzers()
        => [
            .. typeof(SelectorAnalyzer).Assembly
                .GetTypes()
                .Where(type => type.IsAssignableTo(typeof(DiagnosticAnalyzer)) && !type.IsAbstract)
                .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!),
        ];
}
