using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators.Parsers;

internal sealed class ErrorKeyMaps
{
    private static readonly ConditionalWeakTable<Compilation, Cache> Caches = new();

    private readonly Cache _cache;

    private readonly CancellationToken _cancellationToken;

    private readonly List<EquatableArray<ErrorKeyMapModel>> _recorded = [];

    private ErrorKeyMaps(Cache cache, CancellationToken cancellationToken)
    {
        _cache = cache;
        _cancellationToken = cancellationToken;
    }

    public static ErrorKeyMaps Create(Compilation compilation, CancellationToken cancellationToken)
        => new(Caches.GetValue(compilation, static _ => new()), cancellationToken);

    public static EquatableArray<ErrorKeyMapModel> Merge(ImmutableArray<ErrorKeyMapModel> maps)
    {
        if (maps.Length < 2)
        {
            return new(maps);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var distinct = ImmutableArray.CreateBuilder<ErrorKeyMapModel>(maps.Length);

        foreach (var map in maps)
        {
            if (seen.Add(map.Type))
            {
                distinct.Add(map);
            }
        }

        distinct.Sort(Compare);

        return new(distinct.ToImmutable());
    }

    public string? Body(ITypeSymbol type)
    {
        if (Root(type) is not { } root)
        {
            return null;
        }

        var name = Parsability.FullName(root);

        if (!_cache.Closures.TryGetValue(root, out var closure))
        {
            closure = _cache.Closures.GetOrAdd(root, Closure(root, name));
        }

        if (closure.Count == 0)
        {
            return null;
        }

        _recorded.Add(closure);

        return name;
    }

    public EquatableArray<ErrorKeyMapModel> ToArray()
        => _recorded.Count switch
        {
            0 => EquatableArray<ErrorKeyMapModel>.Empty,
            1 => _recorded[0],
            _ => Merge([.. _recorded.SelectMany(closure => closure)]),
        };

    private static int Compare(ErrorKeyMapModel left, ErrorKeyMapModel right)
        => string.CompareOrdinal(left.Type, right.Type);

    private EquatableArray<ErrorKeyMapModel> Closure(ITypeSymbol root, string rootName)
    {
        var maps = ImmutableArray.CreateBuilder<ErrorKeyMapModel>();
        var pending = new Queue<(ITypeSymbol Type, string Name)>();
        var discovered = new HashSet<string>(StringComparer.Ordinal) { rootName };

        pending.Enqueue((root, rootName));

        while (pending.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            var (current, currentName) = pending.Dequeue();
            var shapes = Describe(current);
            var members = ImmutableArray.CreateBuilder<ErrorKeyMemberModel>(shapes.Length);

            foreach (var shape in shapes)
            {
                if (shape is { Nested: { } mapped, NestedName: { } name } && discovered.Add(name))
                {
                    pending.Enqueue((mapped, name));
                }

                members.Add(new(shape.Name, shape.Key, shape.NestedName));
            }

            maps.Add(new(currentName, new(members.MoveToImmutable())));
        }

        maps.Sort(Compare);

        var users = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var needed = new HashSet<string>(StringComparer.Ordinal);
        var found = new Queue<string>();

        foreach (var map in maps)
        {
            foreach (var member in map.Members)
            {
                if (member.Key is not null && needed.Add(map.Type))
                {
                    found.Enqueue(map.Type);
                }

                if (member.Type is not { } type)
                {
                    continue;
                }

                if (!users.TryGetValue(type, out var known))
                {
                    users.Add(type, known = []);
                }

                known.Add(map.Type);
            }
        }

        while (found.Count > 0)
        {
            if (!users.TryGetValue(found.Dequeue(), out var known))
            {
                continue;
            }

            foreach (var user in known)
            {
                if (needed.Add(user))
                {
                    found.Enqueue(user);
                }
            }
        }

        var pruned = ImmutableArray.CreateBuilder<ErrorKeyMapModel>(needed.Count);

        foreach (var map in maps)
        {
            if (needed.Contains(map.Type))
            {
                pruned.Add(new(
                    map.Type,
                    new(map.Members
                        .Where(member => member.Key is not null || Needed(member.Type))
                        .Select(member => Needed(member.Type) ? member : member with { Type = null })
                        .ToImmutableArray())));
            }
        }

        return new(pruned.MoveToImmutable());

        bool Needed(string? type) => type is not null && needed.Contains(type);
    }

    private ImmutableArray<MemberShape> Describe(ITypeSymbol type)
    {
        if (_cache.Shapes.TryGetValue(type, out var known))
        {
            return known;
        }

        var expanding = type.IsDefinition
            ? null
            : new HashSet<string>(
                Describe(type.OriginalDefinition)
                    .Where(shape => shape.Expands)
                    .Select(shape => shape.Name),
                StringComparer.Ordinal);
        var shapes = ImmutableArray.CreateBuilder<MemberShape>();

        foreach (var member in Parsability
            .Hierarchy(type)
            .Concat(type.TypeKind == TypeKind.Interface ? type.AllInterfaces : [])
            .Concat(DerivedTypes(type).SelectMany(Parsability.Hierarchy))
            .SelectMany(declaring => declaring.GetMembers())
            .Where(member => member is
                    IPropertySymbol { IsStatic: false, IsIndexer: false }
                    or IFieldSymbol { IsStatic: false, IsConst: false, IsImplicitlyDeclared: false }
                && (member.DeclaredAccessibility == Accessibility.Public
                    || member.GetAttributes().Any(attribute => attribute.AttributeClass?.Is(
                        "System.Text.Json.Serialization.JsonIncludeAttribute") == true)))
            .GroupBy(member => member.Name)
            .Select(group => group.First()))
        {
            var mapped = Root(member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type);
            var expands = expanding?.Contains(member.Name) ?? (mapped is not null && Expands(mapped));

            shapes.Add(new(
                member.Name,
                member
                    .GetAttributes()
                    .FirstOrDefault(attribute => attribute.AttributeClass?.Is(
                        "System.Text.Json.Serialization.JsonPropertyNameAttribute") == true)
                    ?.ConstructorArguments
                    .FirstOrDefault()
                    .Value as string,
                expands ? null : mapped,
                expands || mapped is null ? null : Parsability.FullName(mapped),
                expands));
        }

        return _cache.Shapes.GetOrAdd(type, shapes.ToImmutable());

        static IEnumerable<ITypeSymbol> DerivedTypes(ITypeSymbol type)
            => type
                .GetAttributes()
                .Where(attribute => attribute.AttributeClass?.Is(
                    "System.Text.Json.Serialization.JsonDerivedTypeAttribute") == true)
                .Select(attribute => attribute.ConstructorArguments.FirstOrDefault().Value)
                .OfType<ITypeSymbol>();
    }

    private static INamedTypeSymbol? Root(ITypeSymbol type)
    {
        var current = ParameterParser.Unwrap(type);
        var collections = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);

        while (Element(current) is { } element && collections.Add(current))
        {
            if (current is INamedTypeSymbol
                && Element(current.OriginalDefinition) is { } declared
                && Expands(declared))
            {
                return null;
            }

            current = ParameterParser.Unwrap(element);
        }

        return current is INamedTypeSymbol
            {
                TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface,
                SpecialType: SpecialType.None,
            } mapped
            && !InSystem(mapped.ContainingNamespace)
                ? mapped
                : null;

        static bool InSystem(INamespaceSymbol scope)
            => scope.ContainingNamespace is { IsGlobalNamespace: false } parent
                ? InSystem(parent)
                : scope.Name == "System";

        static ITypeSymbol? Element(ITypeSymbol type)
            => type switch
            {
                IArrayTypeSymbol array => array.ElementType,
                { SpecialType: SpecialType.System_String } => null,
                _ => Parsability
                    .Hierarchy(type)
                    .Concat(type.AllInterfaces)
                    .OfType<INamedTypeSymbol>()
                    .FirstOrDefault(implemented => implemented.OriginalDefinition.SpecialType
                        == SpecialType.System_Collections_Generic_IEnumerable_T)
                    ?.TypeArguments[0],
            };
    }

    private static bool Expands(ITypeSymbol type)
        => ParameterParser.Unwrap(type) switch
        {
            IArrayTypeSymbol array => Expands(array.ElementType),
            INamedTypeSymbol named => named.TypeArguments.Any(argument => argument is not ITypeParameterSymbol
                    && MentionsTypeParameter(argument))
                || (named.ContainingType is { } containing && Expands(containing)),
            _ => false,
        };

    private static bool MentionsTypeParameter(ITypeSymbol type)
        => type switch
        {
            ITypeParameterSymbol => true,
            INamedTypeSymbol named => named.TypeArguments.Any(MentionsTypeParameter)
                || (named.ContainingType is { } containing && MentionsTypeParameter(containing)),
            IArrayTypeSymbol array => MentionsTypeParameter(array.ElementType),
            IPointerTypeSymbol pointer => MentionsTypeParameter(pointer.PointedAtType),
            IFunctionPointerTypeSymbol function => MentionsTypeParameter(function.Signature.ReturnType)
                || function.Signature.Parameters.Any(parameter => MentionsTypeParameter(parameter.Type)),
            _ => false,
        };

    private readonly record struct MemberShape(
        string Name,
        string? Key,
        INamedTypeSymbol? Nested,
        string? NestedName,
        bool Expands);

    private sealed class Cache
    {
        public ConcurrentDictionary<ITypeSymbol, EquatableArray<ErrorKeyMapModel>> Closures { get; } =
            new(SymbolEqualityComparer.Default);

        public ConcurrentDictionary<ITypeSymbol, ImmutableArray<MemberShape>> Shapes { get; } =
            new(SymbolEqualityComparer.Default);
    }
}
