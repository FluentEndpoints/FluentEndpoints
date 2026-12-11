using System.Linq;
using System.Threading;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FluentEndpoints.Generators.Parsers;

internal static class ValidatorParser
{
    public const string Validator = "FluentEndpoints.Validation.Validator`1";

    public static ValidatorModel? Parse(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var type = context.SemanticModel.GetDeclaredSymbol((ClassDeclarationSyntax)context.Node, cancellationToken);

        return type is not null
            && context.SemanticModel.Compilation.GetTypeByMetadataName(Validator) is { } validator
            && Target(type, validator) is { } target
                ? new(Parsability.FullName(type), Parsability.FullName(target), RegistrationProblem(type) is null)
                : null;
    }

    public static ITypeSymbol? Target(INamedTypeSymbol type, INamedTypeSymbol validator)
        => type is { TypeKind: TypeKind.Class, IsAbstract: false, IsGenericType: false }
            ? ValidatedType(type, validator)
            : null;

    public static ITypeSymbol? ValidatedType(ITypeSymbol type, INamedTypeSymbol validator)
        => Parsability
            .Hierarchy(type)
            .OfType<INamedTypeSymbol>()
            .FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, validator))
            ?.TypeArguments[0];

    public static string? RegistrationProblem(INamedTypeSymbol type)
    {
        if (!IsAccessible(type))
        {
            return "it or a type it is nested in is private, protected or file-local";
        }

        var constructors = type.InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public)
            .ToList();

        if (constructors.Count == 0)
        {
            return "it has no public constructor";
        }

        return constructors.Any(constructor => constructor.Parameters.All(Suppliable))
            ? null
            : "dependency injection cannot supply its constructor parameter "
                + $"'{constructors.SelectMany(constructor => constructor.Parameters).First(p => !Suppliable(p)).Name}'";

        static bool Suppliable(IParameterSymbol parameter)
            => parameter.HasExplicitDefaultValue
                || parameter.Type is { IsReferenceType: true, SpecialType: not SpecialType.System_String };
    }

    public static bool IsAccessible(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal
                || current.DeclaredAccessibility
                    is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
            {
                return false;
            }
        }

        return true;
    }
}
