using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Validation.Analyzers;

internal static class Diagnostics
{
    private const string Category = "FluentEndpoints.Validation";

    private const string HelpLink =
        "https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/diagnostics.md#";

    public static readonly DiagnosticDescriptor InvalidSelector = new(
        id: "FE1001",
        title: "Rule selector must return its parameter or one of its members",
        messageFormat: "The selector '{0}' must return its parameter or one of its properties or fields, " +
                       "such as 'x => x.Name'",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Validation error paths come from the selector's source text, so the selector must be " +
                     "a lambda whose body is its parameter or one property or field access on it. " +
                     "Validate nested objects with SetValidator or ChildRules.",
        helpLinkUri: HelpLink + "fe1001");

    public static readonly DiagnosticDescriptor ExplicitExpression = new(
        id: "FE1002",
        title: "Selector expression is supplied by the compiler",
        messageFormat: "Do not pass the '{0}' argument; the compiler supplies the selector's source text",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A parameter that CallerArgumentExpression fills from a selector, such as 'expression' or " +
                     "'otherExpression', must not be passed explicitly.",
        helpLinkUri: HelpLink + "fe1002");

    public static readonly DiagnosticDescriptor UnusedCondition = new(
        id: "FE1003",
        title: "A condition applies only to the rules added after it",
        messageFormat: "No rule follows this {0}, so its condition applies to nothing",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "When(condition), WhenAsync(condition) and WhenValid() return the rules the condition " +
                     "applies to. Add rules after it, or, for When and WhenValid, pass them as a block.",
        helpLinkUri: HelpLink + "fe1003");

    public static readonly DiagnosticDescriptor RuleOutsideBlock = new(
        id: "FE1004",
        title: "Rules in a block go through the block's parameter",
        messageFormat: "'{0}' here adds to the validator, not to the block it is in; " +
                       "call it on the block's parameter",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Inside a When, Otherwise or WhenValid block or ChildRules, RuleFor, RuleForEach, When, " +
                     "WhenAsync, WhenValid and Include on the validator add an unconditional rule to the " +
                     "validator itself. Call them on the block's parameter instead.",
        helpLinkUri: HelpLink + "fe1004");

    public static readonly DiagnosticDescriptor ScopedValidatorDependency = new(
        id: "FE1005",
        title: "Validator takes the scoped IValidator<T>",
        messageFormat: "Constructor parameter '{0}' takes '{1}', which AddValidator registers as scoped, " +
                       "into a singleton validator; take '{2}' or the validator class instead",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "AddValidator registers the validator class as a singleton and IValidator<T> as scoped. " +
                     "A singleton validator that takes IValidator<T> captures a scoped service.",
        helpLinkUri: HelpLink + "fe1005");

    public static readonly DiagnosticDescriptor UnnamedPlaceholder = new(
        id: "FE1006",
        title: "Message placeholder must be a name or a member access",
        messageFormat: "The message placeholder '{0}' must be a name or a member access, such as 'limit' or " +
                       "'options.Max'; give any other value a local",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The key of a placeholder in a default message is its source text, which a translation uses " +
                     "to refer to the value as {key}. Only a name, this, a predefined type or a member access " +
                     "on one of them has a stable key; assign any other value to a local and use the local.",
        helpLinkUri: HelpLink + "fe1006");
}
