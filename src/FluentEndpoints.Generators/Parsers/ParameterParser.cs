using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace FluentEndpoints.Generators.Parsers;

internal static class ParameterParser
{
    private static readonly (string Metadata, string Attribute, BindingSource Source)[] ExplicitSources =
    [
        ("Microsoft.AspNetCore.Http.Metadata.IFromRouteMetadata", "FromRoute", BindingSource.Route),
        ("Microsoft.AspNetCore.Http.Metadata.IFromQueryMetadata", "FromQuery", BindingSource.Query),
        ("Microsoft.AspNetCore.Http.Metadata.IFromHeaderMetadata", "FromHeader", BindingSource.Header),
    ];

    private const string FromBodyMetadata = "Microsoft.AspNetCore.Http.Metadata.IFromBodyMetadata";

    private const string FromFormMetadata = "Microsoft.AspNetCore.Http.Metadata.IFromFormMetadata";

    private const string AsParametersAttribute = "Microsoft.AspNetCore.Http.AsParametersAttribute";

    private const int EmptyBodyBehaviorAllow = 1;

    private static readonly string[] ServiceSources =
    [
        "Microsoft.AspNetCore.Http.Metadata.IFromServiceMetadata",
        "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute",
    ];

    private readonly record struct Resolved(
        BindingSource Source,
        string RequestName,
        bool IsExplicit,
        string? Detail = null);

    private readonly record struct Binding(
        ITypeSymbol ValueType,
        ITypeSymbol? Element,
        ITypeSymbol ParseType,
        ValueParser? Parser,
        AttributeData? FromBody,
        Resolved Resolved);

    public static ParameterModel Parse(
        IParameterSymbol parameter,
        ErrorKeyMaps? keyMaps,
        CancellationToken cancellationToken)
        => Parse(
            $"{parameter.Ordinal}",
            parameter.Name,
            parameter.Type,
            parameter.GetAttributes(),
            parameter,
            IsOptional(
                parameter.Type,
                parameter.GetAttributes(),
                parameter.HasExplicitDefaultValue,
                isRequired: false),
            parameter.ContainingAssembly,
            keyMaps,
            cancellationToken);

    public static ParameterModel Parse(
        string id,
        string name,
        ITypeSymbol type,
        ImmutableArray<AttributeData> attributes,
        IParameterSymbol? parameter,
        bool isOptional,
        IAssemblySymbol assembly,
        ErrorKeyMaps? keyMaps,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (valueType, element, parseType, parser, fromBody, (source, requestName, isExplicit, detail)) =
            Bind(name, type, attributes, parameter, assembly);
        var (construction, members, problem) = source == BindingSource.AsParameters
            ? AsParametersParser.Parse(type, id, assembly, keyMaps, cancellationToken)
            : (null, EquatableArray<ParameterModel>.Empty, null);

        return new(
            Id: id,
            Name: name,
            Type: type.TypeKind == TypeKind.Dynamic
                ? type
                    .ToCode(Constants.TypeFormat)
                    .Replace("dynamic", "object")
                : type.ToCode(Constants.TypeFormat),
            Source: problem is null ? source : BindingSource.Unsupported,
            RequestName: requestName,
            IsExplicit: isExplicit,
            IsOptional: isOptional,
            DisallowsNull: HasAnalysisAttribute(attributes, "DisallowNullAttribute"),
            AllowEmpty: isOptional
                || fromBody?.NamedArguments
                    .Any(a => a is { Key: "EmptyBodyBehavior", Value.Value: EmptyBodyBehaviorAllow }) == true,
            IsNullableValueType: type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T,
            IsValueType: valueType.IsValueType,
            DefaultValue: parameter is null ? null : FormatDefaultValue(parameter, valueType),
            HasDefault: parameter?.HasExplicitDefaultValue == true,
            Parser: parser,
            ParseType: parseType.ToCode(SymbolDisplayFormat.FullyQualifiedFormat),
            IsArray: element is not null,
            IsElementOptional: element is { NullableAnnotation: not NullableAnnotation.NotAnnotated },
            IsElementNullableValueType: element?.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T,
            IsEndpointMetadataProvider: type
                .Is("Microsoft.AspNetCore.Http.Metadata.IEndpointMetadataProvider"),
            IsEndpointParameterMetadataProvider: type
                .Is("Microsoft.AspNetCore.Http.Metadata.IEndpointParameterMetadataProvider"),
            Members: members,
            Construction: construction,
            Detail: problem ?? detail,
            KeyMap: source is BindingSource.Body or BindingSource.QueryOrBody ? keyMaps?.Body(type) : null);
    }

    public static bool IsValidated(IParameterSymbol parameter, CancellationToken cancellationToken)
    {
        var assembly = parameter.ContainingAssembly;

        return Bind(parameter.Name, parameter.Type, parameter.GetAttributes(), parameter, assembly)
            .Resolved
            .Source switch
        {
            BindingSource.AsParameters => AsParametersParser
                .Parse(parameter.Type, $"{parameter.Ordinal}", assembly, keyMaps: null, cancellationToken)
                .Problem is null,
            var source => source.IsValidated(),
        };
    }

    public static bool IsAsParameters(ImmutableArray<AttributeData> attributes)
        => attributes.Any(a => a.AttributeClass?.Is(AsParametersAttribute) == true);

    public static bool IsOptional(
        ITypeSymbol type,
        ImmutableArray<AttributeData> attributes,
        bool hasDefault,
        bool isRequired)
    {
        if (HasAnalysisAttribute(attributes, "NotNullAttribute"))
        {
            return hasDefault;
        }

        if (!type.IsValueType
            && (HasAnalysisAttribute(attributes, "MaybeNullAttribute")
                || HasAnalysisAttribute(attributes, "MaybeNullWhenAttribute")))
        {
            return true;
        }

        return type.NullableAnnotation switch
        {
            NullableAnnotation.Annotated => true,
            NullableAnnotation.None => !isRequired,
            _ => hasDefault,
        };
    }

    private static Binding Bind(
        string name,
        ITypeSymbol type,
        ImmutableArray<AttributeData> attributes,
        IParameterSymbol? parameter,
        IAssemblySymbol assembly)
    {
        var valueType = Unwrap(type);
        var element = valueType is IArrayTypeSymbol { Rank: 1, ElementType: var item } ? item : null;
        var parseType = Unwrap(element ?? valueType);
        var stringValues = Parsability.IsStringValues(valueType);
        var parser = stringValues ? ValueParser.StringValues : Parsability.Find(parseType);
        var fromBody = attributes.FirstOrDefault(a => a.AttributeClass?.Is(FromBodyMetadata) == true);
        var shapeProblem = parameter is { RefKind: not RefKind.None }
            ? "ref, in and out parameters cannot be bound"
            : type switch
            {
                { TypeKind: TypeKind.Pointer } => $"'{Display(type)}' is a pointer, which cannot be bound",
                { TypeKind: TypeKind.FunctionPointer }
                    => $"'{Display(type)}' is a function pointer, which cannot be bound",
                { IsRefLikeType: true } => $"'{Display(type)}' is a ref struct, which cannot be bound",
                _ => null,
            };

        return new(
            valueType,
            element,
            parseType,
            parser,
            fromBody,
            shapeProblem is null
                ? FindSource(
                    name,
                    type,
                    parseType,
                    attributes,
                    parser,
                    stringValues || element is not null,
                    fromBody,
                    assembly)
                : new Resolved(BindingSource.Unsupported, name, false, shapeProblem));
    }

    private static bool HasAnalysisAttribute(ImmutableArray<AttributeData> attributes, string name)
        => attributes.Any(attribute => attribute.AttributeClass is { } type
            && type.Name == name
            && type.ContainingNamespace.HasName("System.Diagnostics.CodeAnalysis"));

    private static string Unbindable(ITypeSymbol type, IAssemblySymbol assembly)
    {
        var valueType = Unwrap(type);
        var parseType = Unwrap(
            valueType is IArrayTypeSymbol { Rank: 1, ElementType: var element } ? element : valueType);

        if (!Parsability.IsBindable(valueType) && Parsability.HasStaticBindAsync(valueType))
        {
            var name = NotAnnotated(valueType);
            var owned = SymbolEqualityComparer.Default.Equals(valueType.ContainingAssembly, assembly);
            var wrap = "wrap it in a class that implements IBindableFromHttpContext<T>";

            return valueType.IsValueType
                ? $"'{name}' has a BindAsync method, but IBindableFromHttpContext<T> requires a class: "
                    + (owned ? $"implement IParsable<{name}> or wrap '{name}' in a class" : wrap)
                : $"'{name}' has a BindAsync method but does not implement IBindableFromHttpContext<{name}>: "
                    + (owned ? "implement it" : wrap)
                    + ", or mark the parameter [FromBody] if it is a JSON body";
        }

        if (Parsability.HasStaticTryParse(parseType))
        {
            var name = NotAnnotated(parseType);

            return $"'{name}' has a TryParse method but does not implement IParsable<{name}>: "
                + (SymbolEqualityComparer.Default.Equals(parseType.ContainingAssembly, assembly)
                    ? "implement it"
                    : "wrap it in a type that implements IParsable<T>")
                + ", or mark the parameter [FromBody] if it is a JSON body";
        }

        return $"'{Display(type)}' cannot be bound from a route, query or header value";
    }

    private static string NotAnnotated(ITypeSymbol type)
        => Display(type.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

    public static ITypeSymbol Unwrap(ITypeSymbol type)
        => type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            ? ((INamedTypeSymbol)type).TypeArguments[0]
            : type;

    private static string Display(ITypeSymbol type)
        => type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

    private static bool IsJson(INamespaceSymbol? scope)
        => scope is { IsGlobalNamespace: false }
            && ((scope.Name.StartsWith("Json", StringComparison.Ordinal)
                    && scope.ContainingNamespace.HasName("System.Text"))
                || IsJson(scope.ContainingNamespace));

    private static Resolved FindSource(
        string name,
        ITypeSymbol type,
        ITypeSymbol parseType,
        ImmutableArray<AttributeData> attributes,
        ValueParser? parser,
        bool multiValued,
        AttributeData? fromBody,
        IAssemblySymbol assembly)
    {
        foreach (var (metadata, attributeName, source) in ExplicitSources)
        {
            if (attributes.FirstOrDefault(a => a.AttributeClass?.Is(metadata) == true) is { } attribute)
            {
                var requestName = RequestNameOf(attribute) ?? name;

                if (Custom(attribute, attributeName, "Name") is { } custom)
                {
                    return new(BindingSource.Unsupported, requestName, true, custom);
                }

                if (parser is null)
                {
                    return new(BindingSource.Unsupported, requestName, true, Unbindable(type, assembly));
                }

                if (multiValued && source == BindingSource.Route)
                {
                    return new(
                        BindingSource.Unsupported,
                        requestName,
                        true,
                        "arrays and StringValues cannot be bound from a route value; use [FromQuery] or [FromHeader]");
                }

                return new(source, requestName, true);
            }
        }

        BindingSource? special = type switch
        {
            _ when type.HasName("Microsoft.AspNetCore.Http.HttpContext") => BindingSource.HttpContext,
            _ when type.HasName("Microsoft.AspNetCore.Http.HttpRequest") => BindingSource.HttpRequest,
            _ when type.HasName("Microsoft.AspNetCore.Http.HttpResponse") => BindingSource.HttpResponse,
            _ when type.HasName("System.Security.Claims.ClaimsPrincipal") => BindingSource.User,
            _ when type.HasName("System.Threading.CancellationToken") => BindingSource.CancellationToken,
            _ when type.HasName("System.IO.Stream") => BindingSource.BodyStream,
            _ when type.HasName("System.IO.Pipelines.PipeReader") => BindingSource.BodyPipe,
            _ when type.HasName("Microsoft.AspNetCore.Http.IFormFile") => BindingSource.FormFile,
            _ when type.HasName("Microsoft.AspNetCore.Http.IFormFileCollection") => BindingSource.FormFiles,
            _ when type.HasName("Microsoft.AspNetCore.Http.IFormCollection") => BindingSource.FormValue,
            _ => null,
        };

        if (fromBody is not null)
        {
            if (Custom(fromBody, "FromBody", "EmptyBodyBehavior") is { } custom)
            {
                return new(BindingSource.Unsupported, name, true, custom);
            }

            return new(
                special is BindingSource.BodyStream or BindingSource.BodyPipe or BindingSource.FormValue
                    ? special.Value
                    : BindingSource.Body,
                name,
                true);
        }

        if (attributes.FirstOrDefault(a => a.AttributeClass?.Is(FromFormMetadata) == true) is { } fromForm)
        {
            if (Custom(fromForm, "FromForm", "Name") is { } custom)
            {
                return new(BindingSource.Unsupported, name, true, custom);
            }

            var requestName = RequestNameOf(fromForm);

            return special switch
            {
                BindingSource.FormFile => new(BindingSource.FormFile, requestName ?? name, true),
                BindingSource.FormFiles when string.IsNullOrEmpty(requestName)
                    => new(BindingSource.FormFiles, name, true),
                BindingSource.FormFiles => new(
                    BindingSource.Unsupported,
                    name,
                    false,
                    "IFormFileCollection binds every uploaded file, so [FromForm] cannot have a Name"),
                _ => new(BindingSource.FormValue, name, false),
            };
        }

        if (attributes.Any(a => a.AttributeClass is { } attributeClass && ServiceSources.Any(attributeClass.Is)))
        {
            return new(BindingSource.Service, name, false);
        }

        if (IsAsParameters(attributes))
        {
            return new(BindingSource.AsParameters, name, true);
        }

        if (special is { } value)
        {
            return new(value, name, false);
        }

        if (Parsability.IsBindable(Unwrap(type)))
        {
            var bindable = NotAnnotated(Unwrap(type));

            return parser is null
                ? new(BindingSource.BindAsync, name, false)
                : new(
                    BindingSource.Unsupported,
                    name,
                    false,
                    $"'{bindable}' implements both IParsable<{bindable}> and IBindableFromHttpContext<{bindable}>: "
                    + "mark the parameter with [FromRoute], [FromQuery] or [FromHeader], or remove one interface");
        }

        if (Parsability.HasStaticBindAsync(Unwrap(type))
            || (parser is null && Parsability.HasStaticTryParse(parseType)))
        {
            return new(BindingSource.Unsupported, name, false, Unbindable(type, assembly));
        }

        if (parser is null)
        {
            return type.TypeKind == TypeKind.Delegate
                || (type is { TypeKind: TypeKind.Interface } or { TypeKind: TypeKind.Class, IsAbstract: true }
                    && !type.Is("System.Collections.IEnumerable")
                    && !IsJson(type.ContainingNamespace)
                    && !type.GetAttributes().Any(a => IsJson(a.AttributeClass?.ContainingNamespace)))
                ? new(BindingSource.Abstract, name, false, Display(type))
                : new(BindingSource.Body, name, false);
        }

        return new(multiValued ? BindingSource.QueryOrBody : BindingSource.RouteOrQuery, name, false);
    }

    private static string? RequestNameOf(AttributeData attribute)
        => attribute.NamedArguments.FirstOrDefault(a => a.Key == "Name").Value.Value as string;

    private static string? Custom(AttributeData attribute, string aspNet, string argument)
        => attribute.AttributeClass is { } type
            && !type.HasName($"Microsoft.AspNetCore.Mvc.{aspNet}Attribute")
                ? $"'{Display(type)}' is a custom binding attribute, which is read only at run time; "
                    + $"use [{aspNet}({argument} = ...)]"
                : null;

    private static string? FormatDefaultValue(IParameterSymbol parameter, ITypeSymbol valueType)
    {
        if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is not { } value)
        {
            return null;
        }

        var literal = SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false);

        return value switch
        {
            _ when valueType.TypeKind == TypeKind.Enum
                => $"({valueType.ToCode(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})",
            float f when float.IsNaN(f) => "float.NaN",
            float f when float.IsInfinity(f) => f > 0 ? "float.PositiveInfinity" : "float.NegativeInfinity",
            float f when f == 0 && 1 / f < 0 => "-0F",
            float => $"{literal}F",
            double d when double.IsNaN(d) => "double.NaN",
            double d when double.IsInfinity(d) => d > 0 ? "double.PositiveInfinity" : "double.NegativeInfinity",
            double d when d == 0 && 1 / d < 0 => "-0D",
            double => $"{literal}D",
            decimal d when d == 0
                && decimal.GetBits(d)[3] < 0
                && parameter.Type.SpecialType == SpecialType.System_Decimal
                => "-" + SymbolDisplay.FormatPrimitive(
                    decimal.Negate(d),
                    quoteStrings: true,
                    useHexadecimalNumbers: false) + "M",
            decimal => $"{literal}M",
            _ => literal,
        };
    }
}
