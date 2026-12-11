using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FluentEndpoints.Generators.Parsers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Generators.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndpointHandleAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    [
        Diagnostics.MissingHandle,
        Diagnostics.InvalidHandle,
        Diagnostics.AmbiguousHandle,
        Diagnostics.UnsupportedEndpoint,
    ];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            var endpointInterface = start.Compilation.GetTypeByMetadataName(Constants.IEndpoint);
            if (endpointInterface is null)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(
                ctx => Analyze(ctx, endpointInterface),
                SyntaxKind.ClassDeclaration,
                SyntaxKind.RecordDeclaration,
                SyntaxKind.StructDeclaration,
                SyntaxKind.RecordStructDeclaration);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, INamedTypeSymbol endpointInterface)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        if (declaration.BaseList is null)
        {
            return;
        }

        var type = context.SemanticModel.GetDeclaredSymbol(declaration, context.CancellationToken);
        if (type is null || !EndpointParser.IsEndpoint(type))
        {
            return;
        }

        var interfaceSyntax = FindInterface(
            declaration,
            endpointInterface,
            context.SemanticModel,
            context.CancellationToken);
        if (interfaceSyntax is null
            && (type.Interfaces.Contains(endpointInterface, SymbolEqualityComparer.Default)
                || type.DeclaringSyntaxReferences
                    .Select(reference => reference.GetSyntax(context.CancellationToken))
                    .First(node => node is TypeDeclarationSyntax { BaseList: not null }) != declaration))
        {
            return;
        }

        if (EndpointParser.UnsupportedReason(type) is { } reason)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.UnsupportedEndpoint,
                declaration.Identifier.GetLocation(),
                type.Name,
                reason));
            return;
        }

        var handles = EndpointParser.Handles(type);

        if (handles.Length == 0)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.MissingHandle,
                interfaceSyntax?.GetLocation() ?? declaration.Identifier.GetLocation(),
                type.Name));
            return;
        }

        if (handles.Length > 1)
        {
            foreach (var handle in handles)
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(Diagnostics.AmbiguousHandle, handle.Locations[0], type.Name, handles.Length));
            }

            return;
        }

        var single = handles[0];
        if (!EndpointParser.IsUsable(single))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidHandle, single.Locations[0], type.Name));
        }
    }

    private static BaseTypeSyntax? FindInterface(
        TypeDeclarationSyntax declaration,
        INamedTypeSymbol endpointInterface,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var baseType in declaration.BaseList!.Types)
        {
            var symbol = semanticModel.GetTypeInfo(baseType.Type, cancellationToken).Type;
            if (SymbolEqualityComparer.Default.Equals(symbol, endpointInterface))
            {
                return baseType;
            }
        }

        return null;
    }
}
