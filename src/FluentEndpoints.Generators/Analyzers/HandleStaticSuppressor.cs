using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Generators.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HandleStaticSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Rule = new(
        id: "FESP0001",
        suppressedDiagnosticId: "CA1822",
        justification: "IEndpoint.Handle is invoked on a DI-resolved instance by generated code "
                       + "and must remain an instance method.");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [Rule];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        var endpointInterface = context.Compilation.GetTypeByMetadataName(Constants.IEndpoint);
        if (endpointInterface is null)
        {
            return;
        }

        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            if (IsEndpointHandle(diagnostic, endpointInterface, context))
            {
                context.ReportSuppression(Suppression.Create(Rule, diagnostic));
            }
        }
    }

    private static bool IsEndpointHandle(
        Diagnostic diagnostic,
        INamedTypeSymbol endpointInterface,
        SuppressionAnalysisContext context)
    {
        var tree = diagnostic.Location.SourceTree;
        if (tree is null)
        {
            return false;
        }

        var node = tree.GetRoot(context.CancellationToken).FindNode(diagnostic.Location.SourceSpan);
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is null || method.Identifier.Text != Constants.HandleMethodName)
        {
            return false;
        }

        var symbol = context.GetSemanticModel(tree).GetDeclaredSymbol(method, context.CancellationToken);
        return symbol is { IsStatic: false }
            && symbol.ContainingType.AllInterfaces.Contains(endpointInterface, SymbolEqualityComparer.Default);
    }
}
