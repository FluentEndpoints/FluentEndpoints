namespace FluentEndpoints.Validation;

/// <summary>Describes one rule of a validator, for tools such as an OpenAPI generator.</summary>
/// <param name="Path">The path of the member the rule applies to.</param>
/// <param name="Metadata">The metadata of the rule.</param>
/// <param name="IsCollectionItem"><see langword="true"/> for a rule on the items of a collection member.</param>
public sealed record RuleDescription(string Path, IRuleMetadata Metadata, bool IsCollectionItem = false);
