using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Validation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MessagePlaceholderAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Diagnostics.UnnamedPlaceholder];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.RuleMessage") is { } message)
            {
                start.RegisterOperationAction(
                    ctx => Analyze(ctx, message),
                    OperationKind.InterpolatedStringAppendFormatted);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol message)
    {
        if (((IInterpolatedStringAppendOperation)context.Operation).AppendCall is not IInvocationOperation
            {
                TargetMethod.Parameters: [{ Type.SpecialType: SpecialType.System_Object }, ..],
                Arguments: [{ Value.Syntax: var placeholder }, ..],
            } call
            || !SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, message)
            || (IsName(placeholder)
                && placeholder
                    .DescendantTrivia(placeholder.Span)
                    .All(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                        || trivia.IsKind(SyntaxKind.EndOfLineTrivia))))
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(Diagnostics.UnnamedPlaceholder, placeholder.GetLocation(), placeholder.ToString()));
    }

    private static bool IsName(SyntaxNode syntax) => syntax switch
    {
        IdentifierNameSyntax or ThisExpressionSyntax or PredefinedTypeSyntax => true,
        MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access =>
            access.Name is IdentifierNameSyntax && IsName(access.Expression),
        _ => false,
    };
}
