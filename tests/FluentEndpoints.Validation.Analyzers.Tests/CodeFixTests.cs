using System.Collections.Immutable;
using FluentEndpoints.Validation.Analyzers.CodeFixes;
using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class CodeFixTests
{
    private static readonly RemoveExpressionArgumentCodeFixProvider s_provider = new();

    [Theory]
    [InlineData("""RuleFor(x => x.Name, "Name");""", "RuleFor(x => x.Name);")]
    [InlineData("""RuleFor(x => x.Name, expression: "Name");""", "RuleFor(x => x.Name);")]
    [InlineData("""RuleFor(expression: "Name", selector: x => x.Name);""", "RuleFor(selector: x => x.Name);")]
    [InlineData("""RuleFor(selector: x => x.Name, expression: "Name");""", "RuleFor(selector: x => x.Name);")]
    [InlineData("""RuleForEach(x => x.Tags, "Tags");""", "RuleForEach(x => x.Tags);")]
    [InlineData("""RuleForEach(x => x.Tags, expression: "Tags");""", "RuleForEach(x => x.Tags);")]
    [InlineData("""RuleFor(x => x.Name, "Name").NotEmpty();""", "RuleFor(x => x.Name).NotEmpty();")]
    [InlineData(
        """RuleFor(x => x.Name).NotEmpty().RuleFor(x => x.Tags, "Tags").NotEmpty();""",
        "RuleFor(x => x.Name).NotEmpty().RuleFor(x => x.Tags).NotEmpty();")]
    [InlineData(
        """When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name, "Name").NotEmpty());""",
        "When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name).NotEmpty());")]
    public async Task Explicit_Expression_Is_Removed(string statement, string expected)
    {
        var fixedSource = await FixAsync(TestSources.Validator(statement));

        fixedSource.ShouldBe(TestSources.Validator(expected));
    }

    [Theory]
    [InlineData("""RuleFor(x => x.Weight, "Weight").NotNull();""", "RuleFor(x => x.Weight).NotNull();")]
    [InlineData("""RuleForEach(x => x.Scores, "Scores").NotNull();""", "RuleForEach(x => x.Scores).NotNull();")]
    public async Task Explicit_Expression_Is_Removed_From_A_Nullable_Value_Member(string statement, string expected)
    {
        var fixedSource = await FixAsync(TestSources.Validator(statement, "Parcel"));

        fixedSource.ShouldBe(TestSources.Validator(expected, "Parcel"));
    }

    [Fact]
    public async Task Multiline_Call_Keeps_Its_Layout()
    {
        var fixedSource = await FixAsync(TestSources.Validator("""
            RuleFor(
                x => x.Name,
                "Name");
            """));

        fixedSource.ShouldBe(TestSources.Validator("""
            RuleFor(
                x => x.Name);
            """));
    }

    [Theory]
    [InlineData("""Func<Person, string> selector = x => x.Name; RuleFor(selector, "Name");""")]
    [InlineData("""Func<Person, string> selector = x => x.Name; RuleFor(selector, expression: "Name");""")]
    [InlineData("""Func<Person, string> selector = x => x.Name; RuleFor(expression: "Name", selector: selector);""")]
    [InlineData("""Func<Person, List<string>> selector = x => x.Tags; RuleForEach(selector, "Tags");""")]
    public async Task Forwarded_Selector_Gets_No_Fix(string statement)
    {
        using var workspace = new AdhocWorkspace();

        var (_, actions, _) = await RegisterAsync(workspace, TestSources.Validator(statement));

        actions.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(
        """RuleFor(x => x.End).GreaterThan(x => x.Start, "Start");""",
        "RuleFor(x => x.End).GreaterThan(x => x.Start);")]
    [InlineData(
        """RuleFor(x => x.End).Equal(x => x.Start, null, "Start");""",
        "RuleFor(x => x.End).Equal(x => x.Start, null);")]
    [InlineData(
        """RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Max, toExpression: "Max");""",
        "RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Max);")]
    public async Task Comparand_Expression_Is_Removed(string statement, string expected)
    {
        var fixedSource = await FixAsync(TestSources.Validator(statement, "Booking"));

        fixedSource.ShouldBe(TestSources.Validator(expected, "Booking"));
    }

    [Theory]
    [InlineData(
        """RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Max, "Start", "Max");""",
        """RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Max, toExpression: "Max");""")]
    [InlineData(
        """
        Func<Booking, int> max = x => x.Max;
        RuleFor(x => x.End).ExclusiveBetween(x => x.Start, max, "Start", "Max");
        """,
        """
        Func<Booking, int> max = x => x.Max;
        RuleFor(x => x.End).ExclusiveBetween(x => x.Start, max, toExpression: "Max");
        """)]
    public async Task Arguments_After_A_Removed_Expression_Keep_Their_Parameter(string statement, string expected)
    {
        var fixedSource = await FixAsync(TestSources.Validator(statement, "Booking"), "\"Start\"");

        fixedSource.ShouldBe(TestSources.Validator(expected, "Booking"));
    }

    [Fact]
    public async Task Multiline_Between_Keeps_Its_Layout_When_An_Argument_Is_Named()
    {
        var fixedSource = await FixAsync(
            TestSources.Validator(
                """
                RuleFor(x => x.End).InclusiveBetween(
                    x => x.Start,
                    x => x.Max,
                    "Start",
                    "Max");
                """,
                "Booking"),
            "\"Start\"");

        fixedSource.ShouldBe(TestSources.Validator(
            """
            RuleFor(x => x.End).InclusiveBetween(
                x => x.Start,
                x => x.Max,
                toExpression: "Max");
            """,
            "Booking"));
    }

    [Fact]
    public async Task Expression_Of_A_Forwarded_Comparand_Gets_No_Fix()
    {
        using var workspace = new AdhocWorkspace();
        var source = TestSources.Validator(
            """
            Func<Booking, int> max = x => x.Max;
            RuleFor(x => x.End).InclusiveBetween(x => x.Start, max, "Start", "Max");
            """,
            "Booking");

        var (_, actions, _) = await RegisterAsync(workspace, source, "\"Max\"");

        actions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Fix_All_Removes_Every_Explicit_Expression_In_The_Document()
    {
        using var workspace = new AdhocWorkspace();
        var (document, actions, _) = await RegisterAsync(
            workspace,
            TestSources.Validator(
                """
                RuleFor(x => x.End, "One").NotEqual(0);
                RuleFor(x => x.Start).InclusiveBetween(x => x.End, x => x.Max, "Two");
                RuleFor(x => x.Max).GreaterThan(x => x.Start, "Three");
                """,
                "Booking"),
            "\"One\"");
        var context = new FixAllContext(
            document,
            s_provider,
            FixAllScope.Document,
            actions.Single().EquivalenceKey,
            s_provider.FixableDiagnosticIds,
            new AnalyzerDiagnosticProvider(),
            TestContext.Current.CancellationToken);

        var action = await s_provider.GetFixAllProvider().ShouldNotBeNull().GetFixAsync(context);

        var operations = await action
            .ShouldNotBeNull()
            .GetOperationsAsync(TestContext.Current.CancellationToken);
        var changed = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution
            .GetDocument(document.Id)
            .ShouldNotBeNull();
        (await changed.GetTextAsync(TestContext.Current.CancellationToken))
            .ToString()
            .ShouldBe(TestSources.Validator(
                """
                RuleFor(x => x.End).NotEqual(0);
                RuleFor(x => x.Start).InclusiveBetween(x => x.End, x => x.Max);
                RuleFor(x => x.Max).GreaterThan(x => x.Start);
                """,
                "Booking"));
        (await AnalyzerDiagnosticsAsync(changed.Project, TestContext.Current.CancellationToken))
            .ShouldBeEmpty();
    }

    private static async Task<string> FixAsync(string source, string? argument = null)
    {
        using var workspace = new AdhocWorkspace();

        var (document, actions, explicitCount) = await RegisterAsync(workspace, source, argument);

        var operations = await actions
            .Single(action => action.Title == "Let the compiler supply the selector text")
            .GetOperationsAsync(TestContext.Current.CancellationToken);
        var changed = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution
            .GetDocument(document.Id)!;

        var compilation = (await changed.Project.GetCompilationAsync(TestContext.Current.CancellationToken))!;
        compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(candidate => candidate.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        (await compilation
            .WithAnalyzers(AnalyzerRunner.CreateAnalyzers())
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken))
            .Count(candidate => candidate.Id == "FE1002")
            .ShouldBe(explicitCount - 1);

        return (await changed.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
    }

    private static async Task<(Document Document, List<CodeAction> Actions, int ExplicitCount)> RegisterAsync(
        AdhocWorkspace workspace,
        string source,
        string? argument = null)
    {
        var document = CreateDocument(workspace, source);

        var diagnostics = await AnalyzerDiagnosticsAsync(document.Project, TestContext.Current.CancellationToken);
        var explicitExpressions = diagnostics
            .Where(candidate => s_provider.FixableDiagnosticIds.Contains(candidate.Id))
            .ToList();
        var diagnostic = explicitExpressions.Single(
            candidate => argument is null || TestSources.TextOf(candidate) == argument);
        var actions = new List<CodeAction>();
        await s_provider.RegisterCodeFixesAsync(new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken));

        return (document, actions, explicitExpressions.Count);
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
                    .WithMetadataReferences(AnalyzerRunner.References))
            .AddDocument("Validator.cs", source);

    private static async Task<ImmutableArray<Diagnostic>> AnalyzerDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken)
    {
        var compilation = await project.GetCompilationAsync(cancellationToken);

        return await compilation
            .ShouldNotBeNull()
            .WithAnalyzers(AnalyzerRunner.CreateAnalyzers())
            .GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    private sealed class AnalyzerDiagnosticProvider : FixAllContext.DiagnosticProvider
    {
        public override async Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken)
            => await AnalyzerDiagnosticsAsync(project, cancellationToken);

        public override async Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken)
            => (await AnalyzerDiagnosticsAsync(project, cancellationToken))
                .Where(diagnostic => !diagnostic.Location.IsInSource);

        public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
            Document document,
            CancellationToken cancellationToken)
        {
            var tree = await document.GetSyntaxTreeAsync(cancellationToken);

            return (await AnalyzerDiagnosticsAsync(document.Project, cancellationToken))
                .Where(diagnostic => diagnostic.Location.SourceTree == tree);
        }
    }
}
