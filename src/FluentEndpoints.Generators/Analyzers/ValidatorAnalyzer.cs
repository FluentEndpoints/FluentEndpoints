using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using FluentEndpoints.Generators.Parsers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FluentEndpoints.Generators.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValidatorAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        =>
        [
            Diagnostics.AmbiguousValidators,
            Diagnostics.UnfitValidator,
            Diagnostics.UnregistrableValidator,
            Diagnostics.SkippedMemberValidator,
        ];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            if (Method(start.Compilation, Constants.IEndpoint, "Map") is not { } map)
            {
                return;
            }

            var validator = start.Compilation.GetTypeByMetadataName(ValidatorParser.Validator);
            Lazy<ILookup<ITypeSymbol, INamedTypeSymbol>>? registered = null;
            Lazy<ILookup<ITypeSymbol, (INamedTypeSymbol Validator, string Problem)>>? unregistrable = null;

            if (validator is not null)
            {
                var validators = new Lazy<ImmutableArray<(INamedTypeSymbol Type, ITypeSymbol Target, string? Problem)>>(
                    () =>
                    [
                        .. start.Compilation
                            .GetSymbolsWithName(static _ => true, SymbolFilter.Type, start.CancellationToken)
                            .OfType<INamedTypeSymbol>()
                            .Select(type => (Type: type, Target: ValidatorParser.Target(type, validator)))
                            .Where(candidate => candidate.Target is not null)
                            .Select(candidate => (
                                candidate.Type,
                                candidate.Target!,
                                ValidatorParser.RegistrationProblem(candidate.Type))),
                    ]);
                registered = new Lazy<ILookup<ITypeSymbol, INamedTypeSymbol>>(() => validators.Value
                    .Where(candidate => candidate.Problem is null)
                    .ToLookup(
                        ITypeSymbol (candidate) => candidate.Target,
                        candidate => candidate.Type,
                        SymbolEqualityComparer.Default));
                unregistrable = new Lazy<ILookup<ITypeSymbol, (INamedTypeSymbol Validator, string Problem)>>(
                    () => validators.Value
                        .Where(candidate => candidate.Problem is not null)
                        .ToLookup(
                            ITypeSymbol (candidate) => candidate.Target,
                            candidate => (Validator: candidate.Type, Problem: candidate.Problem!),
                            SymbolEqualityComparer.Default));
            }

            var addValidation = Methods(start.Compilation, "FluentEndpoints.ValidationExtensions", "AddValidation");

            if (!addValidation.IsEmpty)
            {
                var disable = Method(
                    start.Compilation,
                    "Microsoft.AspNetCore.Builder.ValidationEndpointConventionBuilderExtensions",
                    "DisableValidation");

                start.RegisterSymbolStartAction(
                    context => AnalyzeEndpoint(
                        context,
                        map,
                        addValidation,
                        disable,
                        validator,
                        registered,
                        unregistrable),
                    SymbolKind.NamedType);
            }
        });
    }

    private static void AnalyzeEndpoint(
        SymbolStartAnalysisContext context,
        IMethodSymbol map,
        ImmutableArray<IMethodSymbol> addValidation,
        IMethodSymbol? disable,
        INamedTypeSymbol? validator,
        Lazy<ILookup<ITypeSymbol, INamedTypeSymbol>>? registered,
        Lazy<ILookup<ITypeSymbol, (INamedTypeSymbol Validator, string Problem)>>? unregistrable)
    {
        var endpoint = (INamedTypeSymbol)context.Symbol;

        if (EndpointParser.FindHandle(endpoint) is not { } handle)
        {
            return;
        }

        var endpointMap = endpoint.FindImplementationForInterfaceMember(map);
        var parameters = handle.Parameters
            .SelectMany(parameter => Keys(parameter.Type).Select(type => (Type: type, Parameter: parameter)))
            .ToLookup(ITypeSymbol (entry) => entry.Type, entry => entry.Parameter, SymbolEqualityComparer.Default);
        var settled = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var disabled = false;

        context.RegisterSyntaxNodeAction(
            node =>
            {
                if (!SymbolEqualityComparer.Default.Equals(node.ContainingSymbol, endpointMap))
                {
                    return;
                }

                foreach (var invocation in node.Node.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (node.SemanticModel.GetSymbolInfo(invocation, node.CancellationToken).Symbol
                        is not IMethodSymbol method)
                    {
                        continue;
                    }

                    var definition = (method.ReducedFrom ?? method.AssociatedExtensionImplementation ?? method)
                        .OriginalDefinition;

                    if (SymbolEqualityComparer.Default.Equals(definition, disable))
                    {
                        disabled = true;
                    }
                    else if (addValidation.Contains(definition, SymbolEqualityComparer.Default)
                        && method.TypeArguments[0] is { TypeKind: not TypeKind.Error } chosen)
                    {
                        var location = invocation.Expression switch
                        {
                            MemberAccessExpressionSyntax access => access.Name.GetLocation(),
                            MemberBindingExpressionSyntax binding => binding.Name.GetLocation(),
                            _ => invocation.GetLocation(),
                        };

                        if (validator is not null
                            && ValidatorParser.ValidatedType(chosen, validator) is { } target
                            && parameters[target]
                                .Any(parameter => ParameterParser.IsValidated(parameter, node.CancellationToken)))
                        {
                            settled.Add(target);

                            if (chosen is INamedTypeSymbol named
                                && SymbolEqualityComparer.Default.Equals(
                                    named.ContainingAssembly,
                                    node.Compilation.Assembly)
                                && ValidatorParser.RegistrationProblem(named) is { } problem)
                            {
                                node.ReportDiagnostic(Diagnostic.Create(
                                    Diagnostics.UnregistrableValidator,
                                    location,
                                    chosen.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                                    target.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                                    problem));
                            }
                        }
                        else
                        {
                            node.ReportDiagnostic(Diagnostic.Create(
                                Diagnostics.UnfitValidator,
                                location,
                                chosen.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                                endpoint.Name));
                        }
                    }
                }
            },
            SyntaxKind.MethodDeclaration);

        if (registered is null || unregistrable is null)
        {
            return;
        }

        context.RegisterSymbolEndAction(end =>
        {
            if (disabled)
            {
                return;
            }

            foreach (var group in parameters)
            {
                if (group.Key.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                    && registered.Value.Contains(ParameterParser.Unwrap(group.Key)))
                {
                    continue;
                }

                IParameterSymbol[] unsettled =
                [
                    .. group.Where(parameter => !Keys(parameter.Type).Any(settled.Contains)
                        && ParameterParser.IsValidated(parameter, end.CancellationToken)),
                ];
                var registrable = registered.Value[group.Key];
                var unusable = unregistrable.Value[group.Key]
                    .Where(candidate => !ValidatorParser.IsAccessible(candidate.Validator)
                        || unsettled.Any(parameter => !Keys(parameter.Type).Any(registered.Value.Contains)));

                if (registrable.Count() > 1 && unsettled.Length > 0)
                {
                    var ordered = registrable
                        .Select(type => (
                            Name: type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                            Full: type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)))
                        .OrderBy(type => type.Name, StringComparer.Ordinal)
                        .ToList();
                    end.ReportDiagnostic(Diagnostic.Create(
                        Diagnostics.AmbiguousValidators,
                        endpoint.Locations.FirstOrDefault(),
                        additionalLocations: null,
                        ImmutableDictionary<string, string?>.Empty.Add(
                            "Validators",
                            string.Join(";", ordered.Select(type => type.Full))),
                        group.Key
                            .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                            .ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                        string.Join(", ", ordered.Select(type => type.Name))));
                }

                if (unusable.Any() && unsettled.Length > 0)
                {
                    foreach (var (name, problem) in unusable
                        .Select(candidate => (
                            Name: candidate.Validator.ToDisplayString(
                                SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                            candidate.Problem))
                        .OrderBy(candidate => candidate.Name, StringComparer.Ordinal))
                    {
                        end.ReportDiagnostic(Diagnostic.Create(
                            Diagnostics.UnregistrableValidator,
                            endpoint.Locations.FirstOrDefault(),
                            name,
                            group.Key
                                .WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                                .ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                            problem));
                    }
                }
            }

            foreach (var parameter in handle.Parameters)
            {
                if (!ParameterParser.IsAsParameters(parameter.GetAttributes())
                    || settled.Contains(parameter.Type)
                    || registered.Value.Contains(parameter.Type)
                    || unregistrable.Value.Contains(parameter.Type))
                {
                    continue;
                }

                foreach (var member in ParameterParser.Parse(parameter, keyMaps: null, end.CancellationToken).Members
                    .Where(member => member.IsValidated))
                {
                    var validators = Parsability
                        .Hierarchy(parameter.Type)
                        .SelectMany(type => type.GetMembers(member.Name))
                        .OfType<IPropertySymbol>()
                        .Where(property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false })
                        .Take(1)
                        .SelectMany(property => Keys(property.Type))
                        .Select(key => registered.Value[key])
                        .FirstOrDefault(found => found.Any());

                    if (validators is not null)
                    {
                        end.ReportDiagnostic(Diagnostic.Create(
                            Diagnostics.SkippedMemberValidator,
                            parameter.Locations.FirstOrDefault(),
                            member.Name,
                            parameter.Type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                            string.Join(
                                ", ",
                                validators
                                    .Select(type => type.ToDisplayString(
                                        SymbolDisplayFormat.CSharpShortErrorMessageFormat))
                                    .OrderBy(name => name, StringComparer.Ordinal))));
                    }
                }
            }
        });

        static ImmutableArray<ITypeSymbol> Keys(ITypeSymbol type)
            => type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                ? [ParameterParser.Unwrap(type), type]
                : [type];
    }

    private static IMethodSymbol? Method(Compilation compilation, string type, string name)
        => Methods(compilation, type, name).FirstOrDefault();

    private static ImmutableArray<IMethodSymbol> Methods(Compilation compilation, string type, string name)
        => compilation.GetTypeByMetadataName(type) is { } symbol
            ? [.. symbol.GetMembers(name).OfType<IMethodSymbol>()]
            : [];
}
