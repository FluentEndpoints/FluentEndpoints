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
using Microsoft.CodeAnalysis.Simplification;

namespace FluentEndpoints.Generators.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AddHandleCodeFixProvider))]
[Shared]
public sealed class AddHandleCodeFixProvider : CodeFixProvider
{
    private const string MissingHandleId = "FE0001";
    private const string HandleMethodName = "Handle";

    public override ImmutableArray<string> FixableDiagnosticIds => [MissingHandleId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var declaration = root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (declaration is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Add 'Handle' method",
                createChangedDocument: ct => AddHandleAsync(context.Document, declaration, ct),
                equivalenceKey: nameof(AddHandleCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> AddHandleAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        var editor = await DocumentEditor.CreateAsync(document, cancellationToken).ConfigureAwait(false);
        var generator = editor.Generator;
        var compilation = editor.SemanticModel.Compilation;

        var task = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");

        var returnType = (TypeSyntax)generator.TypeExpression(task ?? compilation.ObjectType);
        var body = task is null
            ? (ExpressionSyntax)generator.DefaultExpression(compilation.ObjectType)
            : (ExpressionSyntax)generator.MemberAccessExpression(generator.TypeExpression(task), "CompletedTask");

        var method = SyntaxFactory.MethodDeclaration(returnType, HandleMethodName)
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
            .WithExpressionBody(SyntaxFactory.ArrowExpressionClause(body))
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
            .WithLeadingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed)
            .WithAdditionalAnnotations(Simplifier.AddImportsAnnotation);

        editor.AddMember(declaration, method);
        return editor.GetChangedDocument();
    }
}
