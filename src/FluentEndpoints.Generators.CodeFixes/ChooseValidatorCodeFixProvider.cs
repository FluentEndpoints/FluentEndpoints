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
using Microsoft.CodeAnalysis.Simplification;

namespace FluentEndpoints.Generators.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ChooseValidatorCodeFixProvider))]
[Shared]
public sealed class ChooseValidatorCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["FE0009"];

    public override FixAllProvider? GetFixAllProvider() => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var semanticModel = await context.Document
            .GetSemanticModelAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if ((await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false))
                ?.FindNode(diagnostic.Location.SourceSpan)
                .FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration
            || semanticModel?.GetDeclaredSymbol(declaration, context.CancellationToken) is not { } type
            || semanticModel.Compilation.GetTypeByMetadataName("FluentEndpoints.IEndpoint")
                    ?.GetMembers("Map")
                    .FirstOrDefault() is not { } interfaceMap
            || type.FindImplementationForInterfaceMember(interfaceMap)
                is not IMethodSymbol { DeclaringSyntaxReferences: [var reference] } map
            || !SymbolEqualityComparer.Default.Equals(map.ContainingType, type)
            || await reference.GetSyntaxAsync(context.CancellationToken).ConfigureAwait(false)
                is not MethodDeclarationSyntax method
            || context.Document.Project.GetDocument(method.SyntaxTree) is not { } document
            || await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false)
                is not { } mapModel
            || mapModel.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Builder.RouteHandlerBuilder")
                is not { } routeHandlerBuilder)
        {
            return;
        }

        var routes = method
            .DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .Select(node => node switch
            {
                ArrowExpressionClauseSyntax clause => clause.Expression,
                ExpressionStatementSyntax statement => statement.Expression,
                EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax } initializer => initializer.Value,
                _ => null,
            })
            .OfType<InvocationExpressionSyntax>()
            .Where(invocation => SymbolEqualityComparer.Default.Equals(
                    mapModel.GetTypeInfo(invocation, context.CancellationToken).Type,
                    routeHandlerBuilder)
                && invocation.GetFirstToken().Parent is { } receiver
                && SymbolEqualityComparer.Default.Equals(
                    mapModel.GetSymbolInfo(receiver, context.CancellationToken).Symbol,
                    map.Parameters[0]))
            .ToImmutableArray();
        if (routes.IsEmpty)
        {
            return;
        }

        if (diagnostic.Properties.TryGetValue("Validators", out var validators) && validators is not null)
        {
            var symbols = validators
                .Split(';')
                .Select(name => mapModel.GetSpeculativeTypeInfo(
                    routes[0].SpanStart,
                    SyntaxFactory.ParseTypeName(name),
                    SpeculativeBindingOption.BindAsTypeOrNamespace).Type)
                .OfType<INamedTypeSymbol>()
                .ToList();

            foreach (var symbol in symbols)
            {
                var shortName = symbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
                var title = symbols.Count(other => other.ToDisplayString(
                        SymbolDisplayFormat.CSharpShortErrorMessageFormat) == shortName) > 1
                    ? $"Validate with '{symbol.ToDisplayString()}'"
                    : $"Validate with '{shortName}'";
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title,
                        ct => Task.FromResult(Apply(
                            document,
                            mapModel,
                            routes,
                            SyntaxFactory.GenericName(
                                SyntaxFactory.Identifier("AddValidation"),
                                SyntaxFactory.TypeArgumentList(SyntaxFactory.SingletonSeparatedList(
                                    SyntaxFactory
                                        .ParseTypeName(symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                                        .WithAdditionalAnnotations(Simplifier.Annotation)))),
                            "FluentEndpoints",
                            ct)),
                        equivalenceKey: title),
                    diagnostic);
            }
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                "Disable validation",
                ct => Task.FromResult(Apply(
                    document,
                    mapModel,
                    routes,
                    SyntaxFactory.IdentifierName("DisableValidation"),
                    "Microsoft.AspNetCore.Builder",
                    ct)),
                equivalenceKey: "Disable validation"),
            diagnostic);
    }

    private static Document Apply(
        Document document,
        SemanticModel semanticModel,
        ImmutableArray<InvocationExpressionSyntax> routes,
        SimpleNameSyntax call,
        string import,
        CancellationToken cancellationToken)
    {
        var root = routes[0].SyntaxTree.GetRoot(cancellationToken);
        var lineEnd = root
            .DescendantTrivia()
            .Where(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            .Cast<SyntaxTrivia?>()
            .FirstOrDefault() ?? SyntaxFactory.ElasticLineFeed;

        var changed = root.ReplaceNodes(
            routes,
            (original, rewritten) => Append(
                rewritten,
                call,
                original
                    .DescendantNodes(node => node is InvocationExpressionSyntax or MemberAccessExpressionSyntax)
                    .OfType<MemberAccessExpressionSyntax>()
                    .Select(access => access.OperatorToken)
                    .Where(dot => dot.GetPreviousToken().GetLocation().GetLineSpan().EndLinePosition.Line
                        < dot.GetLocation().GetLineSpan().StartLinePosition.Line)
                    .Cast<SyntaxToken?>()
                    .FirstOrDefault(),
                lineEnd));
        if (changed is CompilationUnitSyntax unit
            && !routes.All(route => semanticModel
                .GetSpeculativeSymbolInfo(
                    route.SpanStart,
                    Append(route, call, null, lineEnd),
                    SpeculativeBindingOption.BindAsExpression)
                .Symbol is IMethodSymbol))
        {
            changed = unit.AddUsings(SyntaxFactory
                .UsingDirective(SyntaxFactory.ParseName(import))
                .WithTrailingTrivia(lineEnd));
        }

        return document.WithSyntaxRoot(changed);
    }

    private static InvocationExpressionSyntax Append(
        InvocationExpressionSyntax route,
        SimpleNameSyntax call,
        SyntaxToken? lineStart,
        SyntaxTrivia lineEnd)
    {
        var dot = SyntaxFactory.Token(SyntaxKind.DotToken);

        return SyntaxFactory
            .InvocationExpression(SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                route.WithoutTrailingTrivia(),
                lineStart is { } start
                    ? dot.WithLeadingTrivia(start.LeadingTrivia
                        .AsEnumerable()
                        .Reverse()
                        .TakeWhile(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                        .Reverse()
                        .Prepend(lineEnd))
                    : dot,
                call))
            .WithTrailingTrivia(route.GetTrailingTrivia());
    }
}
