using System.Collections.Generic;
using System.Linq;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators.Parsers;

internal static class Parsability
{
    public static ValueParser? Find(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String)
        {
            return ValueParser.String;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return ValueParser.Enum;
        }

        if (type.HasName("System.Uri"))
        {
            return ValueParser.Uri;
        }

        return Implements(type, "System.IParsable") ? ValueParser.Parsable : null;
    }

    public static bool IsStringValues(ITypeSymbol type)
        => type.HasName("Microsoft.Extensions.Primitives.StringValues");

    public static bool IsBindable(ITypeSymbol type)
        => Implements(type, "Microsoft.AspNetCore.Http.IBindableFromHttpContext");

    public static bool HasStaticTryParse(ITypeSymbol type)
        => Members(type, "TryParse")
            .OfType<IMethodSymbol>()
            .Any(m => m is { DeclaredAccessibility: Accessibility.Public, IsStatic: true }
                && m.ReturnType.SpecialType == SpecialType.System_Boolean
                && m.Parameters.Length is 2 or 3
                && m.Parameters[0].Type.SpecialType == SpecialType.System_String
                && (m.Parameters.Length == 2 || m.Parameters[1].Type.HasName("System.IFormatProvider"))
                && m.Parameters[m.Parameters.Length - 1] is { RefKind: RefKind.Out, Type: var result }
                && IsOrDerivesFrom(type, result));

    public static bool HasStaticBindAsync(ITypeSymbol type)
        => Members(type, "BindAsync")
            .OfType<IMethodSymbol>()
            .Any(m => m is { DeclaredAccessibility: Accessibility.Public, IsStatic: true }
                && m.ReturnType.HasName("System.Threading.Tasks.ValueTask", arity: 1)
                && IsOrDerivesFrom(type, ((INamedTypeSymbol)m.ReturnType).TypeArguments[0])
                && m.Parameters.Length is 1 or 2
                && m.Parameters[0] is { RefKind: RefKind.None, Type: var context }
                && context.HasName("Microsoft.AspNetCore.Http.HttpContext")
                && (m.Parameters.Length == 1
                    || m.Parameters[1] is { RefKind: RefKind.None, Type: var info }
                    && info.HasName("System.Reflection.ParameterInfo")));

    private static bool IsOrDerivesFrom(ITypeSymbol type, ITypeSymbol candidate)
        => Hierarchy(type).Any(t => t.SpecialType != SpecialType.System_Object
            && SymbolEqualityComparer.Default.Equals(
                t,
                candidate.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                    ? ((INamedTypeSymbol)candidate).TypeArguments[0]
                    : candidate));

    public static bool Is(this ITypeSymbol type, string fullName)
        => Hierarchy(type)
            .Concat(type.AllInterfaces)
            .Any(t => t.HasName(fullName));

    public static bool HasName(this ITypeSymbol type, string fullName, int arity = 0)
        => type is INamedTypeSymbol named && named.Arity == arity && Matches(named, fullName, fullName.Length);

    public static bool HasName(this INamespaceSymbol symbol, string fullName)
        => Matches(symbol, fullName, fullName.Length);

    public static bool HasErrorType(this ITypeSymbol type)
        => type switch
        {
            IErrorTypeSymbol => true,
            IArrayTypeSymbol array => array.ElementType.HasErrorType(),
            INamedTypeSymbol named => named.TypeArguments.Any(HasErrorType)
                || named.ContainingType?.HasErrorType() == true,
            _ => false,
        };

    public static bool IsAwaitable(ITypeSymbol type)
        => Members(type, "GetAwaiter")
            .OfType<IMethodSymbol>()
            .Where(getAwaiter => getAwaiter.Parameters.IsEmpty)
            .Select(getAwaiter => getAwaiter.ReturnType)
            .Any(awaiter => awaiter.Is("System.Runtime.CompilerServices.INotifyCompletion")
                && Members(awaiter, "IsCompleted")
                    .OfType<IPropertySymbol>()
                    .Any(property => property.Type.SpecialType == SpecialType.System_Boolean)
                && Members(awaiter, "GetResult")
                    .OfType<IMethodSymbol>()
                    .Any(getResult => getResult.Parameters.IsEmpty));

    private static bool Matches(ISymbol symbol, string fullName, int end)
    {
        var start = end - symbol.Name.Length;

        return start >= 0
            && string.CompareOrdinal(fullName, start, symbol.Name, 0, symbol.Name.Length) == 0
            && symbol.ContainingSymbol switch
            {
                INamespaceSymbol { IsGlobalNamespace: true } => start == 0,
                INamespaceSymbol or INamedTypeSymbol { Arity: 0 } => start > 0
                    && fullName[start - 1] == '.'
                    && Matches(symbol.ContainingSymbol, fullName, start - 1),
                _ => false,
            };
    }

    private static bool Implements(ITypeSymbol type, string definition)
        => type.AllInterfaces.Any(i => i.HasName(definition, arity: 1)
            && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], type));

    private static IEnumerable<ISymbol> Members(ITypeSymbol type, string name)
        => Hierarchy(type)
            .Concat(type.AllInterfaces)
            .SelectMany(t => t.GetMembers(name));

    public static IEnumerable<ITypeSymbol> Hierarchy(ITypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            yield return current;
        }
    }

    public static string FullName(ITypeSymbol type) => type.ToCode(SymbolDisplayFormat.FullyQualifiedFormat);

    public static string ToCode(this ISymbol symbol, SymbolDisplayFormat format)
        => string.Concat(
            symbol
                .ToDisplayParts(format)
                .Select(part => part.Kind != SymbolDisplayPartKind.Keyword && part.ToString() == "await"
                    ? "@await"
                    : part.ToString()));
}
