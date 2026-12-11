using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators.Analyzers;

internal static class Diagnostics
{
    private const string Category = "FluentEndpoints";

    private const string HelpLink =
        "https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/diagnostics.md#";

    public static readonly DiagnosticDescriptor MissingHandle = new(
        id: "FE0001",
        title: "Endpoint does not declare a Handle method",
        messageFormat: "Endpoint '{0}' must declare a public instance method 'Handle' that processes the request",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A class implementing FluentEndpoints.IEndpoint exposes its request handler "
                     + "as a public instance method named 'Handle'. "
                     + "The source generator mirrors its parameters and return type onto the mapped route.",
        helpLinkUri: HelpLink + "fe0001");

    public static readonly DiagnosticDescriptor InvalidHandle = new(
        id: "FE0002",
        title: "Handle has an unsupported signature",
        messageFormat: "'Handle' on endpoint '{0}' must be a public, non-static, non-generic method",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The handler is invoked on an endpoint instance resolved from dependency injection, " +
                     "so it must be public, must not be static and must not declare type parameters.",
        helpLinkUri: HelpLink + "fe0002");

    public static readonly DiagnosticDescriptor AmbiguousHandle = new(
        id: "FE0003",
        title: "Endpoint declares more than one Handle method",
        messageFormat: "Endpoint '{0}' declares {1} 'Handle' methods; exactly one is required",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The source generator maps a single handler per endpoint; "
                     + "overloads of 'Handle' cannot be told apart.",
        helpLinkUri: HelpLink + "fe0003");

    public static readonly DiagnosticDescriptor ServiceParameter = new(
        id: "FE0004",
        title: "Handle takes a service",
        messageFormat: "Parameter '{0}' of '{1}.Handle' is resolved from services; "
                       + "inject it through the endpoint constructor",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0004");

    public static readonly DiagnosticDescriptor FormParameter = new(
        id: "FE0005",
        title: "Form binding is not supported",
        messageFormat: "Parameter '{0}' of '{1}.Handle' binds a form; "
                       + "only IFormFile and IFormFileCollection are supported, send other data as a JSON body",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0005");

    public static readonly DiagnosticDescriptor MultipleBodies = new(
        id: "FE0006",
        title: "Handle has more than one body",
        messageFormat: "'{0}.Handle' reads the body through '{1}' and '{2}'; "
                       + "an endpoint has one body, and services go through the constructor",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0006");

    public static readonly DiagnosticDescriptor AbstractBody = new(
        id: "FE0007",
        title: "Parameter cannot be read from the body",
        messageFormat: "Parameter '{0}' of '{1}.Handle' would be read from the JSON body, "
                       + "but '{2}' is an interface, an abstract class or a delegate; "
                       + "inject services through the endpoint constructor",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A parameter without a source attribute is read from the JSON body. "
                     + "Mark it [FromBody] to read an interface or an abstract class from the body on purpose.",
        helpLinkUri: HelpLink + "fe0007");

    public static readonly DiagnosticDescriptor UnsupportedParameter = new(
        id: "FE0008",
        title: "Unsupported Handle parameter",
        messageFormat: "Parameter '{0}' of '{1}.Handle' is not supported: {2}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0008");

    public static readonly DiagnosticDescriptor AmbiguousValidators = new(
        id: "FE0009",
        title: "Endpoint must choose a validator",
        messageFormat: "'{0}' has several validators ({1}); choose one in Map with .AddValidation<TValidator>() "
                       + "or turn validation off with .DisableValidation()",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0009");

    public static readonly DiagnosticDescriptor UnfitValidator = new(
        id: "FE0010",
        title: "Validator does not fit the endpoint",
        messageFormat: "'{0}' is not a validator for a parameter of '{1}.Handle'",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0010");

    public static readonly DiagnosticDescriptor UnregistrableValidator = new(
        id: "FE0011",
        title: "Validator cannot be registered",
        messageFormat: "Validator '{0}' for '{1}', which this endpoint takes, cannot be registered: {2}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0011");

    public static readonly DiagnosticDescriptor UnsupportedReturnType = new(
        id: "FE0012",
        title: "Unsupported Handle return type",
        messageFormat: "'{0}.Handle' returns '{1}', which FluentEndpoints does not support",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0012");

    public static readonly DiagnosticDescriptor UnsupportedEndpoint = new(
        id: "FE0013",
        title: "Endpoint type is not supported",
        messageFormat: "Endpoint '{0}' cannot be generated: {1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Generated code registers the endpoint in dependency injection and calls its Map and Handle "
                     + "methods from other files of the assembly, so an endpoint is a non-generic class "
                     + "that the whole assembly can reach.",
        helpLinkUri: HelpLink + "fe0013");

    public static readonly DiagnosticDescriptor AsyncVoidHandle = new(
        id: "FE0014",
        title: "Handle is async void",
        messageFormat: "'{0}.Handle' is async void; return Task or ValueTask so the request waits for it "
                       + "and its exceptions reach ASP.NET Core",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0014");

    public static readonly DiagnosticDescriptor SkippedMemberValidator = new(
        id: "FE0015",
        title: "Validator of an [AsParameters] member does not run",
        messageFormat: "'{0}' of '{1}' has a validator ({2}) that does not run: [AsParameters] members are validated "
                       + "only through a validator for '{1}'; add one that composes it with SetValidator, "
                       + "name a group validator with .AddValidation<TValidator>(), "
                       + "or turn validation off with .DisableValidation()",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0015");

    public static readonly DiagnosticDescriptor MicrosoftValidation = new(
        id: "FE0016",
        title: "Microsoft's validation runs next to FluentEndpoints endpoints",
        messageFormat: "Microsoft's validation does not discover the types FluentEndpoints endpoints take, so their "
                       + "DataAnnotations do not run, and its filter wraps every endpoint that takes a complex type. "
                       + "Validate with FluentEndpoints.Validation instead, or suppress FE0016 when the call serves "
                       + "minimal-API endpoints in the same project.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink + "fe0016");
}
