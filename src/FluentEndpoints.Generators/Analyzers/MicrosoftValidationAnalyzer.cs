using System;
using System.Collections.Immutable;
using System.Linq;
using FluentEndpoints.Generators.Parsers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Generators.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MicrosoftValidationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Diagnostics.MicrosoftValidation];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName(
                    "Microsoft.Extensions.DependencyInjection.ValidationServiceCollectionExtensions")
                is not { ContainingAssembly.Name: "Microsoft.Extensions.Validation" } extensions)
            {
                return;
            }

            var declaresEndpoint = new Lazy<bool>(() => start.Compilation
                .GetSymbolsWithName(static _ => true, SymbolFilter.Type, start.CancellationToken)
                .OfType<INamedTypeSymbol>()
                .Any(EndpointParser.IsEndpoint));

            start.RegisterOperationAction(
                operation =>
                {
                    var invocation = (IInvocationOperation)operation.Operation;

                    if (SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, extensions)
                        && declaresEndpoint.Value)
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(
                            Diagnostics.MicrosoftValidation,
                            invocation.Syntax is InvocationExpressionSyntax
                            {
                                Expression: MemberAccessExpressionSyntax access,
                            }
                                ? access.Name.GetLocation()
                                : invocation.Syntax.GetLocation()));
                    }
                },
                OperationKind.Invocation);
        });
    }
}
