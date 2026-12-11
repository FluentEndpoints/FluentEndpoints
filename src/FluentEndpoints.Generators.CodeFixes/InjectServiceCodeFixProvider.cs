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
using Microsoft.CodeAnalysis.Editing;

namespace FluentEndpoints.Generators.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InjectServiceCodeFixProvider))]
[Shared]
public sealed class InjectServiceCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["FE0004", "FE0007"];

    public override FixAllProvider? GetFixAllProvider() => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics[0];
        var parameter = root?.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<ParameterSyntax>();
        if (parameter is not { Parent.Parent: MethodDeclarationSyntax { Parent: ClassDeclarationSyntax type } method }
            || method.Identifier.Text != "Handle"
            || method.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return;
        }

        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if (semanticModel?.GetDeclaredSymbol(type, context.CancellationToken) is not { } symbol
            || semanticModel.GetDeclaredSymbol(parameter, context.CancellationToken) is not { } parameterSymbol)
        {
            return;
        }

        var attributes = parameterSymbol
            .GetAttributes()
            .Select(attribute => (
                Name: attribute.AttributeClass?.ToDisplayString(),
                attribute.ApplicationSyntaxReference))
            .ToList();
        var fromServices = attributes
            .Where(attribute => attribute.Name == "Microsoft.AspNetCore.Mvc.FromServicesAttribute")
            .Select(attribute => attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken))
            .OfType<AttributeSyntax>()
            .ToList();
        var declarations = symbol.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(context.CancellationToken))
            .OfType<TypeDeclarationSyntax>()
            .ToList();
        if (attributes.Any(attribute => attribute.Name == "Microsoft.AspNetCore.Http.AsParametersAttribute")
            || diagnostic.Id == "FE0004"
                && fromServices.Count == 0
                && attributes.All(attribute =>
                    attribute.Name != "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute")
            || declarations.Any(declaration => declaration.Members
                .OfType<ConstructorDeclarationSyntax>()
                .Any(constructor => !constructor.Modifiers.Any(SyntaxKind.StaticKeyword)))
            || type.ParameterList is null && declarations.Any(declaration => declaration.ParameterList is not null)
            || !semanticModel.LookupSymbols(method.SpanStart, name: parameter.Identifier.Text).IsEmpty)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Inject '{parameter.Identifier.Text}' through the constructor",
                createChangedDocument: ct => InjectAsync(context.Document, parameter, type, fromServices, ct),
                equivalenceKey: nameof(InjectServiceCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> InjectAsync(
        Document document,
        ParameterSyntax parameter,
        ClassDeclarationSyntax type,
        List<AttributeSyntax> fromServices,
        CancellationToken cancellationToken)
    {
        var editor = await DocumentEditor.CreateAsync(document, cancellationToken).ConfigureAwait(false);

        var moved = parameter
            .WithAttributeLists(SyntaxFactory.List(parameter.AttributeLists
                .Select(list => list.WithAttributes(SyntaxFactory.SeparatedList(
                    list.Attributes.Where(attribute => !fromServices.Contains(attribute)))))
                .Where(list => list.Attributes.Count > 0)))
            .WithoutTrivia();

        editor.RemoveNode(parameter);
        editor.ReplaceNode(
            type,
            (node, _) =>
            {
                var current = (ClassDeclarationSyntax)node;
                if (current.ParameterList is { } existing)
                {
                    return current.WithParameterList(existing.AddParameters(moved));
                }

                return current
                    .ReplaceToken(current.Identifier, current.Identifier.WithTrailingTrivia())
                    .WithParameterList(SyntaxFactory
                        .ParameterList(SyntaxFactory.SingletonSeparatedList(moved))
                        .WithTrailingTrivia(current.Identifier.TrailingTrivia));
            });

        return editor.GetChangedDocument();
    }
}
