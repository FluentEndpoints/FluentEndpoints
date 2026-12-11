using System.Collections.Immutable;
using FluentEndpoints.Benchmarks;
using FluentEndpoints.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

if (args is not ["measure", .. var options])
{
    await Console.Error.WriteLineAsync(
        "Usage: FluentEndpoints.Generators.Benchmarks measure [--filter <regex>] [--batches <n>] [--batch-ms <n>] "
        + "[--warmup-ms <n>]");

    return 1;
}

var flat = SyntheticProject.Create(graph: false);
var graph = SyntheticProject.Create(graph: true);
var generator = new ExtensionsGenerator().AsSourceGenerator();
var analysis = new CompilationWithAnalyzersOptions(
    new AnalyzerOptions([]),
    onAnalyzerException: null,
    concurrentAnalysis: false,
    logAnalyzerExecutionTime: false);
ImmutableArray<DiagnosticAnalyzer> analyzers =
[
    .. typeof(ExtensionsGenerator).Assembly
        .GetTypes()
        .Where(type => type.IsAssignableTo(typeof(DiagnosticAnalyzer)) && !type.IsAbstract)
        .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!),
];

foreach (var (name, project) in new[] { ("flat", flat), ("graph", graph) })
{
    NewDriver(project).RunGeneratorsAndUpdateCompilation(project, out var output, out var generated);
    Diagnostic[] problems =
    [
        .. generated
            .Concat(output.GetDiagnostics())
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error),
        .. await new CompilationWithAnalyzers(output, analyzers, analysis).GetAnalyzerDiagnosticsAsync(),
    ];

    if (problems.Length > 0)
    {
        throw new InvalidOperationException(
            $"The {name} project reported {problems.Length} problems:{Environment.NewLine}"
            + string.Join(Environment.NewLine, problems.Take(10)));
    }
}

var endpoint = graph.SyntaxTrees[0];
var root = endpoint.GetRoot();
var renamed = endpoint.WithRootAndOptions(
    root.ReplaceTokens(
        root
            .DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == "body"),
        (token, _) => SyntaxFactory.Identifier(token.LeadingTrivia, "request", token.TrailingTrivia)),
    endpoint.Options);

Compilation edited = graph;
var editedTree = endpoint;
var editedDriver = NewDriver(graph).RunGenerators(graph);
Compilation typed = graph;
var typedTree = endpoint;

await Sampler.MeasureAsync(
    [
        new("Generator.Flat", () => RunFullAsync(flat)),
        new("Generator.Graph", () => RunFullAsync(graph)),
        new("Generator.Edit", () =>
        {
            (edited, editedTree) = Toggle(edited, editedTree);
            editedDriver = editedDriver.RunGenerators(edited);

            return ValueTask.CompletedTask;
        }),
        new("Analyzers.Compilation", async () =>
            await new CompilationWithAnalyzers(graph, analyzers, analysis).GetAnalyzerDiagnosticsAsync()),
        new("Analyzers.Document", async () =>
        {
            (typed, typedTree) = Toggle(typed, typedTree);
            var withAnalyzers = new CompilationWithAnalyzers(typed, analyzers, analysis);

            await withAnalyzers.GetAnalysisResultAsync(
                withAnalyzers.Compilation.GetSemanticModel(typedTree),
                filterSpan: null,
                CancellationToken.None);
        }),
    ],
    options,
    Console.Out);

return 0;

GeneratorDriver NewDriver(CSharpCompilation project)
    => CSharpGeneratorDriver.Create(
        [generator],
        parseOptions: (CSharpParseOptions)project.SyntaxTrees[0].Options);

ValueTask RunFullAsync(CSharpCompilation project)
{
    NewDriver(project).RunGenerators(project.Clone());

    return ValueTask.CompletedTask;
}

(Compilation Compilation, SyntaxTree Tree) Toggle(Compilation compilation, SyntaxTree current)
{
    var next = current == endpoint ? renamed : endpoint;

    return (compilation.ReplaceSyntaxTree(current, next), next);
}
