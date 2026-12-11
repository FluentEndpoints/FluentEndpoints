using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;

namespace FluentEndpoints.Generators.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeHandlePublicCodeFixProvider))]
[Shared]
public sealed class MakeHandlePublicCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["FE0002"];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics[0];
        var method = root?.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is null
            || method.TypeParameterList is not null
            || method.Modifiers.Any(SyntaxKind.PartialKeyword)
            || method.Modifiers.Any(SyntaxKind.OverrideKeyword))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Make 'Handle' a public instance method",
                createChangedDocument: ct => MakePublicAsync(context.Document, method, ct),
                equivalenceKey: nameof(MakeHandlePublicCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> MakePublicAsync(
        Document document,
        MethodDeclarationSyntax method,
        CancellationToken cancellationToken)
    {
        var editor = await DocumentEditor.CreateAsync(document, cancellationToken).ConfigureAwait(false);

        editor.ReplaceNode(
            method,
            (node, generator) => generator.WithAccessibility(
                generator.WithModifiers(node, generator.GetModifiers(node).WithIsStatic(false)),
                Accessibility.Public));

        return editor.GetChangedDocument();
    }
}
