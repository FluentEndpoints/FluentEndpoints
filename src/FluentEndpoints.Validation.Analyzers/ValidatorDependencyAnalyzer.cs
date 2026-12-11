using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Validation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValidatorDependencyAnalyzer : DiagnosticAnalyzer
{
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.MinimallyQualifiedFormat;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [Diagnostics.ScopedValidatorDependency];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(static start =>
        {
            var validator = start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.Validator`1");
            var contract = start.Compilation.GetTypeByMetadataName("FluentEndpoints.Validation.IValidator`1");
            if (validator is not null && contract is not null)
            {
                start.RegisterSymbolAction(ctx => Analyze(ctx, validator, contract), SymbolKind.NamedType);
            }
        });
    }

    private static void Analyze(SymbolAnalysisContext context, INamedTypeSymbol validator, INamedTypeSymbol contract)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        var derives = false;
        for (var baseType = type.BaseType; baseType is not null && !derives; baseType = baseType.BaseType)
        {
            derives = SymbolEqualityComparer.Default.Equals(baseType.OriginalDefinition, validator);
        }

        if (type is not { TypeKind: TypeKind.Class, IsAbstract: false } || !derives)
        {
            return;
        }

        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility != Accessibility.Public)
            {
                continue;
            }

            foreach (var parameter in constructor.Parameters)
            {
                if (parameter.Type is INamedTypeSymbol named
                    && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, contract)
                    && parameter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(context.CancellationToken)
                        is ParameterSyntax syntax)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        Diagnostics.ScopedValidatorDependency,
                        syntax.GetLocation(),
                        parameter.Name,
                        named.ToDisplayString(Format),
                        $"Validator<{named.TypeArguments[0].ToDisplayString(Format)}>"));
                }
            }
        }
    }
}
