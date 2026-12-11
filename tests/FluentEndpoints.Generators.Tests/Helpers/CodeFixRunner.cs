using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;

namespace FluentEndpoints.Generators.Tests.Helpers;

internal static class CodeFixRunner
{
    public static async Task<IReadOnlyList<string>> TitlesAsync(CodeFixProvider provider, string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        var fixes = await FixesAsync(provider, document);

        return [.. fixes.Select(fix => fix.Action.Title)];
    }

    public static async Task<string> FixAsync(CodeFixProvider provider, string source, string title)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        var fixes = await FixesAsync(provider, document);
        var fix = fixes.Single(candidate => candidate.Action.Title == title);
        var operations = await fix.Action.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changed = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution
            .GetDocument(document.Id)!;

        return await VerifiedTextAsync(changed, fix.Diagnostic.Id);
    }

    public static async Task<string> FixAllAsync(CodeFixProvider provider, string source, string title)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        var fixes = await FixesAsync(provider, document);
        var fix = fixes.First(candidate => candidate.Action.Title == title);
        var context = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            fix.Action.EquivalenceKey!,
            provider.FixableDiagnosticIds,
            new AnalyzerDiagnosticProvider(),
            TestContext.Current.CancellationToken);
        var action = (await provider.GetFixAllProvider()!.GetFixAsync(context))!;
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changed = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution
            .GetDocument(document.Id)!;

        return await VerifiedTextAsync(changed, fix.Diagnostic.Id);
    }

    private static async Task<string> VerifiedTextAsync(Document changed, string diagnosticId)
    {
        var compilation = (await changed.Project.GetCompilationAsync(TestContext.Current.CancellationToken))!;
        compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        (await compilation
            .WithAnalyzers(GeneratorRunner.CreateAnalyzers())
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken))
            .Where(diagnostic => diagnostic.Id == diagnosticId)
            .ShouldBeEmpty();
        var text = await changed.GetTextAsync(TestContext.Current.CancellationToken);
        SyntaxFactory
            .ParseSyntaxTree(
                text,
                changed.Project.ParseOptions,
                cancellationToken: TestContext.Current.CancellationToken)
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .ShouldBeEmpty();

        return text.ToString();
    }

    private static Document CreateDocument(AdhocWorkspace workspace, string source)
        => workspace
            .AddProject(
                ProjectInfo
                    .Create(ProjectId.CreateNewId(), VersionStamp.Create(), "TestApp", "TestApp", LanguageNames.CSharp)
                    .WithParseOptions(new CSharpParseOptions(LanguageVersion.CSharp14))
                    .WithCompilationOptions(new CSharpCompilationOptions(
                        OutputKind.DynamicallyLinkedLibrary,
                        nullableContextOptions: NullableContextOptions.Enable))
                    .WithMetadataReferences(GeneratorRunner.References)
                    .WithAnalyzerReferences([new GeneratorReference()]))
            .AddDocument("Endpoint.cs", source);

    private static async Task<List<(Diagnostic Diagnostic, CodeAction Action)>> FixesAsync(
        CodeFixProvider provider,
        Document document)
    {
        var compilation = (await document.Project.GetCompilationAsync(TestContext.Current.CancellationToken))!;
        var diagnostics = await compilation
            .WithAnalyzers(GeneratorRunner.CreateAnalyzers())
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        var fixes = new List<(Diagnostic, CodeAction)>();
        foreach (var diagnostic in diagnostics.Where(candidate => provider.FixableDiagnosticIds.Contains(candidate.Id)))
        {
            await provider.RegisterCodeFixesAsync(new CodeFixContext(
                document,
                diagnostic,
                (action, _) => fixes.Add((diagnostic, action)),
                TestContext.Current.CancellationToken));
        }

        return fixes;
    }

    private sealed class AnalyzerDiagnosticProvider : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken)
            => DiagnosticsAsync(project, null, cancellationToken);

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken)
            => DiagnosticsAsync(project, null, cancellationToken);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
            Document document,
            CancellationToken cancellationToken)
            => DiagnosticsAsync(document.Project, document, cancellationToken);

        private static async Task<IEnumerable<Diagnostic>> DiagnosticsAsync(
            Project project,
            Document? document,
            CancellationToken cancellationToken)
        {
            var compilation = (await project.GetCompilationAsync(cancellationToken))!;
            var diagnostics = await compilation
                .WithAnalyzers(GeneratorRunner.CreateAnalyzers())
                .GetAnalyzerDiagnosticsAsync(cancellationToken);

            var tree = document is null ? null : await document.GetSyntaxTreeAsync(cancellationToken);

            return diagnostics.Where(diagnostic => tree is null || diagnostic.Location.SourceTree == tree);
        }
    }

    private sealed class GeneratorReference : AnalyzerReference
    {
        private readonly ImmutableArray<ISourceGenerator> _generators = [new ExtensionsGenerator().AsSourceGenerator()];

        public override string? FullPath => null;

        public override object Id => typeof(ExtensionsGenerator);

        public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzers(string language) => [];

        public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzersForAllLanguages() => [];

        public override ImmutableArray<ISourceGenerator> GetGenerators(string language) => _generators;
    }
}
