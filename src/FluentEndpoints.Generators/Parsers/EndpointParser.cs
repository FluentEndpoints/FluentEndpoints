using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FluentEndpoints.Generators.Analyzers;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FluentEndpoints.Generators.Parsers;

internal static class EndpointParser
{
    public static EndpointCandidate? Parse(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var symbol = context.SemanticModel.GetDeclaredSymbol((TypeDeclarationSyntax)context.Node, cancellationToken);
        if (symbol is null
            || !IsEndpoint(symbol)
            || UnsupportedReason(symbol) is not null
            || symbol.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax(cancellationToken))
                .First(declaration => declaration is TypeDeclarationSyntax { BaseList: not null }) != context.Node)
        {
            return null;
        }

        var identity = new EndpointIdentity(
            Namespace: MetadataName(symbol.ContainingNamespace),
            Name: symbol.Name,
            MetadataName: MetadataName(symbol),
            FullName: symbol.ToCode(SymbolDisplayFormat.FullyQualifiedFormat));

        if (FindHandle(symbol) is not { } handle
            || (handle.IsAsync && handle.ReturnsVoid)
            || handle.ReturnType.HasErrorType()
            || handle.Parameters.Any(parameter => parameter.Type.HasErrorType()))
        {
            return new EndpointCandidate(identity, null);
        }

        var keyMaps = context.SemanticModel.Compilation.GetTypeByMetadataName(ValidatorParser.Validator) is not null
            ? ErrorKeyMaps.Create(context.SemanticModel.Compilation, cancellationToken)
            : null;
        var parameters = handle.Parameters
            .Select(parameter => ParameterParser.Parse(parameter, keyMaps, cancellationToken))
            .ToImmutableArray();
        var response = ResponseParser.Parse(handle.ReturnType);

        if (response.Kind == ResponseKind.Unsupported || FindProblems(symbol.Name, parameters).Any())
        {
            return new EndpointCandidate(identity, null);
        }

        return new EndpointCandidate(
            identity,
            new EndpointModel(
                FullName: identity.FullName,
                MetadataName: identity.MetadataName,
                Parameters: new EquatableArray<ParameterModel>(parameters),
                Response: response,
                KeyMaps: keyMaps?.ToArray() ?? EquatableArray<ErrorKeyMapModel>.Empty));

        static string MetadataName(ISymbol symbol)
            => symbol.ContainingSymbol switch
            {
                INamespaceSymbol { IsGlobalNamespace: false } parent => $"{MetadataName(parent)}.{symbol.Name}",
                INamedTypeSymbol parent => $"{MetadataName(parent)}+{symbol.Name}",
                _ => symbol.Name,
            };
    }

    public static bool IsEndpoint(INamedTypeSymbol type)
        => type is { IsAbstract: false, TypeKind: TypeKind.Class or TypeKind.Struct }
            && type.AllInterfaces.Any(i => i.HasName(Constants.IEndpoint));

    public static string? UnsupportedReason(INamedTypeSymbol type)
        => type switch
        {
            { TypeKind: TypeKind.Struct } => "it is a struct; declare it as a class or a record class",
            { IsGenericType: true } => "it is generic or nested in a generic type",
            _ when !ValidatorParser.IsAccessible(type)
                => "it or a type it is nested in is private, protected or file-local",
            _ => null,
        };

    public static IMethodSymbol? FindHandle(INamedTypeSymbol symbol)
    {
        if (!IsEndpoint(symbol) || UnsupportedReason(symbol) is not null)
        {
            return null;
        }

        return Handles(symbol) is [var handle] && IsUsable(handle) ? handle : null;
    }

    public static ImmutableArray<IMethodSymbol> Handles(INamedTypeSymbol type)
        => type.GetMembers(Constants.HandleMethodName)
            .OfType<IMethodSymbol>()
            .Where(static m => m.MethodKind == MethodKind.Ordinary)
            .ToImmutableArray();

    public static bool IsUsable(IMethodSymbol handle)
        => handle is { IsStatic: false, IsGenericMethod: false, DeclaredAccessibility: Accessibility.Public };

    public static IEnumerable<(int Index, DiagnosticDescriptor Rule, object?[] Arguments)> FindProblems(
        string endpoint,
        IReadOnlyList<ParameterModel> parameters)
    {
        (string Path, bool IsJson)? first = null;

        for (var i = 0; i < parameters.Count; i++)
        {
            var group = parameters[i].Source == BindingSource.AsParameters;

            foreach (var leaf in parameters[i].Leaves)
            {
                var path = group ? $"{parameters[i].Name}.{leaf.Name}" : leaf.Name;
                var rule = leaf.Source switch
                {
                    BindingSource.Service => Diagnostics.ServiceParameter,
                    BindingSource.FormValue => Diagnostics.FormParameter,
                    BindingSource.Abstract => Diagnostics.AbstractBody,
                    BindingSource.Unsupported => Diagnostics.UnsupportedParameter,
                    _ => null,
                };

                if (rule is not null)
                {
                    yield return (i, rule, [path, endpoint, leaf.Detail]);
                }
                else if (leaf.Source is BindingSource.Body or BindingSource.FormFile or BindingSource.FormFiles)
                {
                    var current = (Path: path, IsJson: leaf.Source == BindingSource.Body);

                    if (first is not { } earlier)
                    {
                        first = current;
                    }
                    else if (current.IsJson || earlier.IsJson)
                    {
                        yield return (i, Diagnostics.MultipleBodies, [endpoint, earlier.Path, path]);
                    }
                }
            }
        }

        foreach (var (index, reason) in FindDuplicates(parameters))
        {
            yield return (index, Diagnostics.UnsupportedParameter, [parameters[index].Name, endpoint, reason]);
        }
    }

    public static IEnumerable<(int Index, string Problem)> FindDuplicates(IReadOnlyList<ParameterModel> parameters)
    {
        var seen = new Dictionary<string, string>();

        for (var i = 0; i < parameters.Count; i++)
        {
            foreach (var (key, owner) in Tracked(parameters[i]))
            {
                if (seen.TryGetValue(key, out var earlier))
                {
                    yield return (i, $"the name '{key}' is used by both {earlier} and {owner}");
                    break;
                }

                seen.Add(key, owner);
            }
        }
    }

    private static IEnumerable<(string Key, string Owner)> Tracked(ParameterModel parameter)
    {
        foreach (var member in parameter.Members)
        {
            if (member.IsTracked)
            {
                yield return (KeyOf(member), $"member '{member.Name}' of '{parameter.Name}'");
            }
        }

        if (parameter.IsTracked)
        {
            yield return (KeyOf(parameter), $"parameter '{parameter.Name}'");
        }
    }

    private static string KeyOf(ParameterModel parameter)
        => parameter.Source == BindingSource.FormFile ? parameter.RequestName : parameter.Name;
}
