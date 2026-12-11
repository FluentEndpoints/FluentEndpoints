using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Generators.Tests.Helpers;

internal sealed record GeneratorRun(
    IReadOnlyList<Diagnostic> AnalyzerDiagnostics,
    IReadOnlyList<Diagnostic> CompilationDiagnostics,
    IReadOnlyDictionary<string, string> Sources,
    GeneratorDriver Driver,
    Compilation Compilation,
    Compilation Output);

internal sealed record RunSettings(
    string AssemblyName = "TestApp",
    IReadOnlyDictionary<string, string>? GlobalOptions = null,
    IReadOnlyList<MetadataReference>? References = null);

internal static class GeneratorRunner
{
    public const string ContainerName = "Assembly_TestApp";

    public const string MappingHintName = "EndpointRouteBuilder.Extensions.g.cs";

    public const string RegistrationHintName = "ServiceCollection.Extensions.g.cs";

    public const string ValidationHintName = "EndpointValidation.g.cs";

    public static readonly MetadataReference[] References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
    ];

    public static Task<GeneratorRun> RunAsync(params string[] sources) => RunAsync(new RunSettings(), sources);

    public static Task<GeneratorRun> RunAsync(RunSettings settings, params string[] sources)
        => RunAsync(References, settings, sources);

    public static Task<GeneratorRun> RunWithoutValidationAsync(params string[] sources)
        => RunAsync(
            [
                .. References.Where(reference =>
                    Path.GetFileName(reference.Display) != "FluentEndpoints.Validation.dll"),
            ],
            new RunSettings(),
            sources);

    private static async Task<GeneratorRun> RunAsync(
        MetadataReference[] references,
        RunSettings settings,
        string[] sources)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp14, DocumentationMode.Diagnose);
        var compilation = CSharpCompilation.Create(
            settings.AssemblyName,
            sources.Select(source => CSharpSyntaxTree.ParseText(source, parseOptions)),
            [.. references, .. settings.References ?? []],
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                allowUnsafe: true)
                .WithSpecificDiagnosticOptions(
                    new Dictionary<string, ReportDiagnostic> { ["CS1591"] = ReportDiagnostic.Suppress }));

        var driver = CSharpGeneratorDriver
            .Create(
                [new ExtensionsGenerator().AsSourceGenerator()],
                parseOptions: parseOptions,
                optionsProvider: new TestAnalyzerConfigOptionsProvider(
                    settings.GlobalOptions ?? new Dictionary<string, string>()),
                driverOptions: new GeneratorDriverOptions(
                    IncrementalGeneratorOutputKind.None,
                    trackIncrementalGeneratorSteps: true))
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        return new(
            AnalyzerDiagnostics: await output
                .WithAnalyzers(CreateAnalyzers())
                .GetAnalyzerDiagnosticsAsync(),
            CompilationDiagnostics:
            [
                .. generatorDiagnostics
                    .Concat(output.GetDiagnostics())
                    .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning),
            ],
            Sources: driver
                .GetRunResult()
                .Results
                .Single()
                .GeneratedSources
                .ToDictionary(source => source.HintName, source => source.SourceText.ToString()),
            Driver: driver,
            Compilation: compilation,
            Output: output);
    }

    public static ImmutableArray<DiagnosticAnalyzer> CreateAnalyzers()
        => [
            .. typeof(ExtensionsGenerator).Assembly
                .GetTypes()
                .Where(type => type.IsAssignableTo(typeof(DiagnosticAnalyzer)) && !type.IsAbstract)
                .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!),
        ];

    public static GeneratorDriver Rerun(GeneratorDriver driver, Compilation edited)
        => driver.RunGenerators(edited);

    public static string EndpointHintName(string metadataName) => $"{metadataName}.Endpoint.g.cs";

    public static bool IsSkipped(GeneratorRun run, string metadataName)
        => run.Sources.TryGetValue(EndpointHintName(metadataName), out var source)
            && source.Contains("throw new global::System.InvalidOperationException(", StringComparison.Ordinal)
            && !source.Contains("EndpointHandler", StringComparison.Ordinal);

    public static string Handler(GeneratorRun run, string endpoint)
        => run.Sources.Values
            .Select(source => Regex.Match(
                source,
                $@"using Endpoint = global::(\w+\.)*{endpoint};.*?(file static class EndpointHandler\b.*)",
                RegexOptions.Singleline))
            .Single(match => match.Success)
            .Groups[2]
            .Value;

    public static (string Id, string Located, string Message)[] Reported(GeneratorRun run)
        => [.. run.AnalyzerDiagnostics
            .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
            .ThenBy(diagnostic => diagnostic.Id, StringComparer.Ordinal)
            .Select(diagnostic => (
                diagnostic.Id,
                diagnostic.Location.SourceTree!
                    .GetText(TestContext.Current.CancellationToken)
                    .ToString(diagnostic.Location.SourceSpan),
                diagnostic.GetMessage()))];

    public static Task<GeneratorRun> RunCityValidator(
        string constructors,
        string map = "builder.MapPost(\"/addresses\")")
        => RunAsync(
            $$"""
            using System;
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Builder;

            namespace TestApp;

            sealed record Address(string City);

            sealed class SaveAddress : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => {{map}};

                public string Handle(Address address) => "";
            }

            sealed class CityValidator : Validator<Address>
            {
                {{constructors}}
            }
            """);
}

internal sealed class TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> globalOptions)
    : AnalyzerConfigOptionsProvider
{
    private static readonly TestAnalyzerConfigOptions s_empty = new(new Dictionary<string, string>());

    public override AnalyzerConfigOptions GlobalOptions { get; } = new TestAnalyzerConfigOptions(globalOptions);

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => s_empty;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => s_empty;
}

internal sealed class TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> options) : AnalyzerConfigOptions
{
    public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        => options.TryGetValue(key, out value);
}
