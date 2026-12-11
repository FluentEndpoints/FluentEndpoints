using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Generators.Analyzers;
using FluentEndpoints.Generators.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class HandleStaticSuppressorTests
{
    [Fact]
    public async Task Handle_Of_An_Endpoint_Is_Suppressed()
    {
        var diagnostics = await ReportCa1822(
            """
            using FluentEndpoints;

            namespace TestApp;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "";
            }
            """);

        diagnostics.ShouldBe([("Handle", "FESP0001")]);
    }

    [Fact]
    public async Task Handle_Of_A_Type_That_Is_Not_An_Endpoint_Is_Not_Suppressed()
    {
        var diagnostics = await ReportCa1822(
            """
            namespace TestApp;

            sealed class Plain
            {
                public string Handle() => "";
            }
            """);

        diagnostics.ShouldBe([("Handle", null)]);
    }

    [Fact]
    public async Task Another_Method_Of_An_Endpoint_Is_Not_Suppressed()
    {
        var diagnostics = await ReportCa1822(
            """
            using FluentEndpoints;

            namespace TestApp;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => Describe();

                public string Describe() => "";
            }
            """);

        diagnostics.ShouldBe([("Handle", "FESP0001"), ("Describe", null)]);
    }

    [Fact]
    public async Task Handle_Of_An_Endpoint_Implementing_The_Interface_Through_A_Base_Class_Is_Suppressed()
    {
        var diagnostics = await ReportCa1822(
            """
            using FluentEndpoints;

            namespace TestApp;

            abstract class EndpointBase : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
            }

            sealed class Ping : EndpointBase
            {
                public string Handle() => "";
            }
            """);

        diagnostics.ShouldBe([("Handle", "FESP0001")]);
    }

    private static async Task<(string Located, string? SuppressedBy)[]> ReportCa1822(string source)
    {
        var run = await GeneratorRunner.RunAsync(source);

        var diagnostics = await run.Compilation
            .WithAnalyzers(
                [new InstanceMethodAnalyzer(), new HandleStaticSuppressor()],
                new CompilationWithAnalyzersOptions(
                    new AnalyzerOptions([]),
                    onAnalyzerException: null,
                    concurrentAnalysis: false,
                    logAnalyzerExecutionTime: false,
                    reportSuppressedDiagnostics: true))
            .GetAllDiagnosticsAsync(TestContext.Current.CancellationToken);

        return [.. diagnostics
            .Where(diagnostic => diagnostic.Id == "CA1822")
            .OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start)
            .Select(diagnostic => (
                diagnostic.Location.SourceTree!
                    .GetText(TestContext.Current.CancellationToken)
                    .ToString(diagnostic.Location.SourceSpan),
                diagnostic.GetSuppressionInfo(run.Compilation)?.ProgrammaticSuppressions.Single().Descriptor.Id))];
    }

    [SuppressMessage("MicrosoftCodeAnalysisCorrectness", "RS1001", Justification = "Created directly")]
    [SuppressMessage("MicrosoftCodeAnalysisCorrectness", "RS1029", Justification = "Stands in for CA1822")]
    [SuppressMessage("MicrosoftCodeAnalysisReleaseTracking", "RS2008", Justification = "Not shipped")]
    private sealed class InstanceMethodAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor s_rule = new(
            "CA1822",
            "Mark members as static",
            "Member does not access instance data and can be marked as static",
            "Performance",
            DiagnosticSeverity.Info,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [s_rule];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSyntaxNodeAction(
                nodeContext =>
                {
                    var method = (MethodDeclarationSyntax)nodeContext.Node;
                    if (!method.Modifiers.Any(SyntaxKind.StaticKeyword))
                    {
                        nodeContext.ReportDiagnostic(Diagnostic.Create(s_rule, method.Identifier.GetLocation()));
                    }
                },
                SyntaxKind.MethodDeclaration);
        }
    }
}
