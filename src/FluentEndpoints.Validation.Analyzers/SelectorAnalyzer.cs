using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Validation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SelectorAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [Diagnostics.InvalidSelector, Diagnostics.ExplicitExpression];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            var library = start.Compilation
                .GetTypeByMetadataName("FluentEndpoints.Validation.IRuleBuilder`2")
                ?.ContainingAssembly;
            var callerArgumentExpression = start.Compilation
                .GetTypeByMetadataName("System.Runtime.CompilerServices.CallerArgumentExpressionAttribute");
            if (library is null || callerArgumentExpression is null)
            {
                return;
            }

            start.RegisterOperationAction(
                ctx => Analyze(ctx, library, callerArgumentExpression),
                OperationKind.Invocation);
        });
    }

    private static void Analyze(
        OperationAnalysisContext context,
        IAssemblySymbol library,
        INamedTypeSymbol callerArgumentExpression)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingAssembly, library))
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter is not { } parameter
                || parameter
                    .GetAttributes()
                    .FirstOrDefault(attribute =>
                        SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, callerArgumentExpression))
                    is not { ConstructorArguments: [{ Value: string target }] }
                || invocation.Arguments.FirstOrDefault(candidate => candidate.Parameter?.Name == target)
                    is not
                    {
                        Parameter.Type.TypeKind: TypeKind.Delegate,
                        Syntax: ArgumentSyntax { Expression: var selector },
                    })
            {
                continue;
            }

            if (argument.ArgumentKind == ArgumentKind.Explicit)
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(Diagnostics.ExplicitExpression, argument.Syntax.GetLocation(), parameter.Name));
            }

            if (!IsMemberSelector(selector, invocation.SemanticModel!, context.CancellationToken))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(Diagnostics.InvalidSelector, selector.GetLocation(), selector.ToString()));
            }
        }
    }

    private static bool IsMemberSelector(
        ExpressionSyntax selector,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        (ParameterSyntax? parameter, ExpressionSyntax? body) = selector switch
        {
            SimpleLambdaExpressionSyntax lambda => (lambda.Parameter, lambda.ExpressionBody),
            ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [var single] } lambda =>
                (single, lambda.ExpressionBody),
            _ => (null, null),
        };

        if (parameter is null)
        {
            return false;
        }

        var name = parameter.Identifier.ValueText;
        switch (body)
        {
            case IdentifierNameSyntax identifier:
                return identifier.Identifier.ValueText == name;

            case MemberAccessExpressionSyntax
            {
                RawKind: (int)SyntaxKind.SimpleMemberAccessExpression,
                Expression: IdentifierNameSyntax target,
                Name: IdentifierNameSyntax member,
            } when target.Identifier.ValueText == name:
                return semanticModel.GetDeclaredSymbol(parameter, cancellationToken)?.Type is { } type
                    && IsInstanceMemberOf(semanticModel.GetSymbolInfo(member, cancellationToken).Symbol, type);

            default:
                return false;
        }
    }

    private static bool IsInstanceMemberOf(ISymbol? member, ITypeSymbol type) =>
        member is IPropertySymbol { IsStatic: false, IsIndexer: false } or IFieldSymbol { IsStatic: false }
        && Declares(type, member.ContainingType);

    private static bool Declares(ITypeSymbol type, INamedTypeSymbol declaringType)
    {
        if (type is ITypeParameterSymbol parameter)
        {
            return parameter.ConstraintTypes.Any(constraint => Declares(constraint, declaringType));
        }

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, declaringType.OriginalDefinition))
            {
                return true;
            }
        }

        return type.AllInterfaces.Any(contract =>
            SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, declaringType.OriginalDefinition));
    }
}
