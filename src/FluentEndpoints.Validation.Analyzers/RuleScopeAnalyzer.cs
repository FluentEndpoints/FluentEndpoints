using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Validation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RuleScopeAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Diagnostics.RuleOutsideBlock];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            var validator = start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.Validator`1");
            var rules = start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.IValidationRules`1");
            if (validator is not null && rules is not null)
            {
                start.RegisterOperationAction(ctx => Analyze(ctx, validator, rules), OperationKind.Invocation);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol validator, INamedTypeSymbol rules)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (invocation is not
            {
                TargetMethod:
                {
                    Name: "RuleFor" or "RuleForEach" or "When" or "WhenAsync" or "WhenValid" or "Include",
                } method,
                Instance: IInstanceReferenceOperation,
                Syntax: InvocationExpressionSyntax { Expression: var callee },
            }
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, validator)
            || !IsInsideBlock(invocation, rules))
        {
            return;
        }

        var name = callee is MemberAccessExpressionSyntax member ? member.Name : callee;
        context.ReportDiagnostic(Diagnostic.Create(
            Diagnostics.RuleOutsideBlock,
            name is GenericNameSyntax generic ? generic.Identifier.GetLocation() : name.GetLocation(),
            method.Name));
    }

    private static bool IsInsideBlock(IOperation operation, INamedTypeSymbol rules)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is IAnonymousFunctionOperation
                {
                    Parent: IDelegateCreationOperation
                    {
                        Parent: IArgumentOperation { Parameter.Type: INamedTypeSymbol { Name: "Action" } action },
                    },
                }
                && action.TypeArguments is [INamedTypeSymbol argument]
                && SymbolEqualityComparer.Default.Equals(argument.OriginalDefinition, rules))
            {
                return true;
            }
        }

        return false;
    }
}
