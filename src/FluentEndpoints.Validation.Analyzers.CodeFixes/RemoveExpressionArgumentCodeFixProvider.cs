using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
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

    public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create(FixAllAsync);

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics[0];
        if (root is null
            || model is null
            || Find(root, model, diagnostic, context.CancellationToken) is not { } found)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Let the compiler supply the selector text",
                createChangedDocument: _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(
                    found.List,
                    Remove(found.List, found.List, found.Invocation, [found.Argument])))),
                equivalenceKey: nameof(RemoveExpressionArgumentCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document?> FixAllAsync(
        FixAllContext context,
        Document document,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null)
        {
            return document;
        }

        var lists = new Dictionary<
            ArgumentListSyntax,
            (IInvocationOperation Invocation, List<ArgumentSyntax> Removed)>();
        foreach (var diagnostic in diagnostics)
        {
            if (Find(root, model, diagnostic, context.CancellationToken) is not { } found)
            {
                continue;
            }

            if (!lists.TryGetValue(found.List, out var entry))
            {
                entry = (found.Invocation, []);
                lists.Add(found.List, entry);
            }

            if (!entry.Removed.Contains(found.Argument))
            {
                entry.Removed.Add(found.Argument);
            }
        }

        return document.WithSyntaxRoot(root.ReplaceNodes(
            lists.Keys,
            (original, rewritten) =>
            {
                var (invocation, removed) = lists[original];
                return Remove(original, rewritten, invocation, removed);
            }));
    }

    private static Removable? Find(
        SyntaxNode root,
        SemanticModel model,
        Diagnostic diagnostic,
        CancellationToken cancellationToken)
    {
        if (root.FindNode(diagnostic.Location.SourceSpan)
            is not ArgumentSyntax
            {
                Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } list,
            } argument)
        {
            return null;
        }

        var callerArgumentExpression = model.Compilation.GetTypeByMetadataName(
            "System.Runtime.CompilerServices.CallerArgumentExpressionAttribute");
        if (model.GetOperation(call, cancellationToken) is not IInvocationOperation invocation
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
            return null;
        }

        return new Removable(argument, list, invocation);
    }

    private static ArgumentListSyntax Remove(
        ArgumentListSyntax original,
        ArgumentListSyntax rewritten,
        IInvocationOperation invocation,
        List<ArgumentSyntax> removed)
    {
        var positions = removed
            .Select(argument => original.Arguments.IndexOf(argument))
            .OrderByDescending(position => position)
            .ToList();
        var arguments = rewritten.Arguments.ToArray();
        foreach (var candidate in invocation.Arguments)
        {
            if (candidate is { Parameter.Name: var name, Syntax: ArgumentSyntax { NameColon: null } next }
                && original.Arguments.IndexOf(next) is var index
                && index > positions[positions.Count - 1]
                && !removed.Contains(next))
            {
                arguments[index] = arguments[index]
                    .WithoutLeadingTrivia()
                    .WithNameColon(SyntaxFactory
                        .NameColon(name)
                        .WithLeadingTrivia(next.GetLeadingTrivia())
                        .WithTrailingTrivia(SyntaxFactory.Space));
            }
        }

        var kept = SyntaxFactory.SeparatedList(arguments, original.Arguments.GetSeparators());
        foreach (var position in positions)
        {
            kept = kept.RemoveAt(position);
        }

        return rewritten.WithArguments(kept);
    }

    private readonly record struct Removable(
        ArgumentSyntax Argument,
        ArgumentListSyntax List,
        IInvocationOperation Invocation);
}
