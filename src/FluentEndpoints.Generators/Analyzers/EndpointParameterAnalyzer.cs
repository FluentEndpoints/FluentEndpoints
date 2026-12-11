using System.Collections.Immutable;
using System.Linq;
using FluentEndpoints.Generators.Models;
using FluentEndpoints.Generators.Parsers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Generators.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndpointParameterAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        =>
        [
            Diagnostics.ServiceParameter,
            Diagnostics.FormParameter,
            Diagnostics.MultipleBodies,
            Diagnostics.AbstractBody,
            Diagnostics.UnsupportedParameter,
            Diagnostics.UnsupportedReturnType,
            Diagnostics.AsyncVoidHandle,
        ];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName(Constants.IEndpoint) is not null)
            {
                start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
            }
        });
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (EndpointParser.FindHandle(type) is not { } handle)
        {
            return;
        }

        var parameters = handle.Parameters
            .Select(parameter => ParameterParser.Parse(parameter, keyMaps: null, context.CancellationToken))
            .ToImmutableArray();

        foreach (var (index, rule, arguments) in EndpointParser.FindProblems(type.Name, parameters))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                rule,
                handle.Parameters[index].Locations.FirstOrDefault(),
                arguments));
        }

        if (handle.IsAsync && handle.ReturnsVoid)
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.AsyncVoidHandle, ReturnTypeLocation(), type.Name));
        }

        if (ResponseParser.Parse(handle.ReturnType).Kind == ResponseKind.Unsupported)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.UnsupportedReturnType,
                ReturnTypeLocation(),
                type.Name,
                handle.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)));
        }

        Location? ReturnTypeLocation()
            => handle.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax(context.CancellationToken))
                .OfType<MethodDeclarationSyntax>()
                .FirstOrDefault()
                ?.ReturnType
                .GetLocation()
                ?? handle.Locations.FirstOrDefault();
    }
}
