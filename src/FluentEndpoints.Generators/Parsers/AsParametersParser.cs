using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators.Parsers;

internal static class AsParametersParser
{
    public static (Construction? Construction, EquatableArray<ParameterModel> Members, string? Problem) Parse(
        ITypeSymbol type,
        string id,
        IAssemblySymbol assembly,
        ErrorKeyMaps? keyMaps,
        CancellationToken cancellationToken)
    {
        var name = type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        if (type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            || type.NullableAnnotation == NullableAnnotation.Annotated)
        {
            return Fail($"'{name}' is nullable, which [AsParameters] does not allow");
        }

        if (type.IsAbstract)
        {
            return Fail($"'{name}' is abstract, so [AsParameters] cannot create it");
        }

        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named)
        {
            return Fail($"'{name}' is not a class or a struct, which [AsParameters] needs");
        }

        var constructors = named.InstanceConstructors
            .Where(c => c.DeclaredAccessibility == Accessibility.Public
                && !(named.IsValueType && c.IsImplicitlyDeclared))
            .ToList();
        var constructor = constructors.Count == 1
            ? constructors[0]
            : constructors.FirstOrDefault(c => c.Parameters.IsEmpty);

        if (constructor is null && !named.IsValueType)
        {
            return Fail(
                constructors.Count > 1
                    ? $"'{name}' has several public constructors and none without parameters, "
                        + "so [AsParameters] cannot choose one"
                    : $"'{name}' has no public constructor, so [AsParameters] cannot create it");
        }

        var declared = Parsability
            .Hierarchy(named)
            .SelectMany(t => t.GetMembers())
            .ToList();
        var properties = declared
            .OfType<IPropertySymbol>()
            .Where(p => p is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false })
            .GroupBy(p => p.Name)
            .Select(group => group.First())
            .ToList();
        var parameters = constructor?.Parameters ?? ImmutableArray<IParameterSymbol>.Empty;
        var bound = new List<(IPropertySymbol Property, IParameterSymbol? Parameter)>();

        foreach (var parameter in parameters)
        {
            var property = parameter.RefKind == RefKind.None
                ? properties.FirstOrDefault(p =>
                    string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
                    && SymbolEqualityComparer.Default.Equals(p.Type, parameter.Type))
                : null;

            if (property is null)
            {
                return Fail(
                    $"constructor parameter '{parameter.Name}' of '{name}' "
                    + "matches no public property of the same type");
            }

            bound.Add((property, parameter));
        }

        if (parameters.IsEmpty)
        {
            bound.AddRange(
                properties
                    .Where(p => p.SetMethod is { DeclaredAccessibility: Accessibility.Public })
                    .Select(p => (p, (IParameterSymbol?)null)));
        }

        var unsettable = declared.FirstOrDefault(m =>
            (m is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })
            && (!parameters.IsEmpty || !bound.Any(b => b.Property.Name == m.Name)));

        if (unsettable is not null
            && constructor?.GetAttributes()
                .Any(a => a.AttributeClass?.Is(
                    "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute") == true) != true)
        {
            return Fail($"'{name}' has the required member '{unsettable.Name}', which [AsParameters] cannot set");
        }

        var members = ImmutableArray.CreateBuilder<ParameterModel>(bound.Count);

        for (var i = 0; i < bound.Count; i++)
        {
            var (property, parameter) = bound[i];
            ImmutableArray<AttributeData> attributes =
                [.. parameter?.GetAttributes() ?? [], .. property.GetAttributes()];

            if (ParameterParser.IsAsParameters(attributes))
            {
                return Fail($"member '{property.Name}' is marked [AsParameters], which cannot be nested");
            }

            var memberType = parameter?.Type ?? property.Type;
            var member = ParameterParser.Parse(
                $"{id}_{i}",
                property.Name,
                memberType,
                attributes,
                parameter,
                ParameterParser.IsOptional(
                    memberType,
                    parameter?.GetAttributes()
                        ?? [.. property.GetAttributes(), .. property.GetMethod?.GetReturnTypeAttributes() ?? []],
                    parameter?.HasExplicitDefaultValue == true,
                    property.IsRequired),
                assembly,
                keyMaps,
                cancellationToken);

            if (member.Source == BindingSource.Unsupported)
            {
                return Fail($"member '{property.Name}' is not supported: {member.Detail}");
            }

            members.Add(member);
        }

        return (
            parameters.IsEmpty ? Construction.Properties : Construction.Constructor,
            new EquatableArray<ParameterModel>(members.ToImmutable()),
            null);
    }

    private static (Construction? Construction, EquatableArray<ParameterModel> Members, string? Problem) Fail(
        string problem)
        => (null, EquatableArray<ParameterModel>.Empty, problem);
}
