using System;
using System.Collections.Immutable;
using System.Linq;
using FluentEndpoints.Generators.Emitters;
using FluentEndpoints.Generators.Models;
using FluentEndpoints.Generators.Parsers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FluentEndpoints.Generators;

[Generator]
public sealed class ExtensionsGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null }
                    or RecordDeclarationSyntax { BaseList: not null },
                transform: static (ctx, ct) => EndpointParser.Parse(ctx, ct))
            .WithTrackingName("Endpoints")
            .Where(static x => x is not null)
            .Select(static (x, _) => x!);

        var models = candidates
            .Where(static candidate => candidate.Model is not null)
            .Select(static (candidate, _) => candidate.Model!);

        var identities = candidates
            .Select(static (candidate, _) => candidate.Identity)
            .Collect()
            .Select(static (x, _) => new EquatableArray<EndpointIdentity>(
                x.OrderBy(e => e.FullName, StringComparer.Ordinal).ToImmutableArray()));

        var assemblyName = context.CompilationProvider.Select(static (c, _) => c.AssemblyName ?? string.Empty);

        var rootNamespace = context.AnalyzerConfigOptionsProvider
            .Select(static (options, _) =>
                options.GlobalOptions.TryGetValue("build_property.RootNamespace", out var value)
                    && !string.IsNullOrWhiteSpace(value)
                    ? value
                    : null)
            .Combine(assemblyName)
            .Select(static (x, _) => EndpointTreeNode.SafeNamespace(x.Left ?? x.Right));

        var naming = identities
            .Combine(rootNamespace)
            .Select(static (x, _) => EndpointNaming.Resolve(x.Left, x.Right))
            .WithTrackingName("Naming");

        var validators = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                transform: static (ctx, ct) => ValidatorParser.Parse(ctx, ct))
            .WithTrackingName("Validators")
            .Where(static x => x is not null)
            .Select(static (x, _) => x!)
            .Collect()
            .Select(static (x, _) => new EquatableArray<ValidatorModel>(
                x
                    .Distinct()
                    .OrderBy(v => v.Type, StringComparer.Ordinal)
                    .ToImmutableArray()));

        var validation = context.CompilationProvider
            .Select(static (c, _) => c.GetTypeByMetadataName(ValidatorParser.Validator) is not null);

        var keyMaps = models
            .SelectMany(static (endpoint, _) => endpoint.KeyMaps)
            .Collect()
            .Select(static (x, _) => ErrorKeyMaps.Merge(x));

        context.RegisterSourceOutput(
            identities
                .Combine(validators)
                .Combine(assemblyName),
            static (spc, input) => spc.AddSource(
                AddEndpointsEmitter.HintName,
                AddEndpointsEmitter.GenerateSource(input.Left.Left, input.Left.Right, input.Right)));
        context.RegisterSourceOutput(
            identities
                .Combine(rootNamespace)
                .Combine(assemblyName),
            static (spc, input) => spc.AddSource(
                MapEndpointsEmitter.HintName,
                MapEndpointsEmitter.GenerateSource(input.Left.Left, input.Left.Right, input.Right)));

        context.RegisterSourceOutput(
            candidates
                .Select(static (candidate, _) => candidate.Model is { KeyMaps.Count: > 0 } model
                    ? candidate with { Model = model with { KeyMaps = EquatableArray<ErrorKeyMapModel>.Empty } }
                    : candidate)
                .Combine(naming)
                .Select(static (x, _) => (
                    Candidate: x.Left,
                    Naming: x.Right.FirstOrDefault(entry => entry.MetadataName == x.Left.Identity.MetadataName)
                        ?? new EndpointNaming(
                            x.Left.Identity.MetadataName,
                            GeneratedNames.EndpointHintName(x.Left.Identity.MetadataName, caseCollision: false),
                            x.Left.Identity.Name)))
                .Combine(assemblyName)
                .Combine(validation),
            static (spc, input) => spc.AddSource(
                input.Left.Left.Naming.HintName,
                input.Left.Left.Candidate.Model is { } model
                    ? EndpointEmitter.GenerateSource(
                        model,
                        input.Left.Left.Naming.EndpointName,
                        input.Left.Right,
                        input.Right)
                    : EndpointEmitter.GenerateSkipped(input.Left.Left.Candidate.Identity, input.Left.Right)));

        var arities = models
            .Select(static (endpoint, _) => endpoint.Parameters.Count(parameter => parameter.IsValidated))
            .Collect()
            .Select(static (x, _) => new EquatableArray<int>(
                x
                    .Where(arity => arity > 0)
                    .Distinct()
                    .OrderBy(arity => arity)
                    .ToImmutableArray()));

        context.RegisterSourceOutput(
            keyMaps
                .Combine(arities)
                .Combine(assemblyName)
                .Combine(validation),
            static (spc, input) =>
            {
                if (input.Right)
                {
                    spc.AddSource(
                        ValidationEmitter.HintName,
                        ValidationEmitter.GenerateSource(
                            input.Left.Left.Left,
                            input.Left.Left.Right,
                            input.Left.Right));
                }
            });
    }
}
