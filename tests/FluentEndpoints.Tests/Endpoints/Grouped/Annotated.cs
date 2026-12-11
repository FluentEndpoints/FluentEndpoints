using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed class AnnotatedQuery
{
    public AnnotatedQuery([NotNull] string? required, [MaybeNull] string optional)
    {
        required ??= string.Empty;
        Required = required;
        Optional = optional;
    }

    public string Required { get; }

    public string Optional { get; }
}

sealed class AnnotatedOptions
{
    [MaybeNull]
    public string Label { get; set; } = string.Empty;

    [DisallowNull]
    public string? Note { get; set; }
}

sealed class Annotated : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/annotated");

    public string Handle([AsParameters] AnnotatedQuery query, [AsParameters] AnnotatedOptions options)
        => $"{query.Required} {query.Optional} {options.Label} {options.Note}";
}
