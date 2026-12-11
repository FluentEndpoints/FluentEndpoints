using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Validation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConditionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Diagnostics.UnusedCondition];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            var validator = start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.Validator`1");
            if (validator is not null)
            {
                start.RegisterOperationAction(ctx => Analyze(ctx, validator), OperationKind.ExpressionStatement);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol validator)
    {
        var statement = (IExpressionStatementOperation)context.Operation;
        if (statement.Operation is IInvocationOperation
            {
                TargetMethod: ({ Name: "When" or "WhenAsync", Parameters.Length: 1 }
                    or { Name: "WhenValid", Parameters.Length: 0 })
                    and var method,
            } invocation
            && SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, validator))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.UnusedCondition,
                invocation.Syntax.GetLocation(),
                method.Name));
        }
    }
}
