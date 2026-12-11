using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace FluentEndpoints.Validation.Analyzers.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RemoveExpressionArgumentCodeFixProvider))]
[Shared]
public sealed class RemoveExpressionArgumentCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["FE1002"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics[0];
        if (root?.FindNode(diagnostic.Location.SourceSpan)
            is not ArgumentSyntax
            {
                Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } list,
            } argument)
        {
            return;
        }

        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var callerArgumentExpression = model?.Compilation.GetTypeByMetadataName(
            "System.Runtime.CompilerServices.CallerArgumentExpressionAttribute");
        if (model?.GetOperation(call, context.CancellationToken) is not IInvocationOperation invocation
            || invocation.Arguments
                .FirstOrDefault(candidate => candidate.Syntax == argument)
                ?.Parameter
                ?.GetAttributes()
                .FirstOrDefault(attribute =>
                    SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, callerArgumentExpression))
                is not { ConstructorArguments: [{ Value: string target }] }
            || !invocation.Arguments.Any(candidate =>
                candidate.Parameter?.Name == target
                && candidate.Syntax is ArgumentSyntax { Expression: AnonymousFunctionExpressionSyntax }))
        {
            return;
        }

        var position = list.Arguments.IndexOf(argument);
        var arguments = list.Arguments.ToArray();
        foreach (var candidate in invocation.Arguments)
        {
            if (candidate is { Parameter.Name: var name, Syntax: ArgumentSyntax { NameColon: null } next }
                && list.Arguments.IndexOf(next) is var index
                && index > position)
            {
                arguments[index] = next
                    .WithoutLeadingTrivia()
                    .WithNameColon(SyntaxFactory
                        .NameColon(name)
                        .WithLeadingTrivia(next.GetLeadingTrivia())
                        .WithTrailingTrivia(SyntaxFactory.Space));
            }
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Let the compiler supply the selector text",
                createChangedDocument: _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(
                    list,
                    list.WithArguments(SyntaxFactory
                        .SeparatedList(arguments, list.Arguments.GetSeparators())
                        .RemoveAt(position))))),
                equivalenceKey: nameof(RemoveExpressionArgumentCodeFixProvider)),
            diagnostic);
    }
}
