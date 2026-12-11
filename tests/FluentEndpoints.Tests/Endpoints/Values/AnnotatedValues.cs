using System.Diagnostics.CodeAnalysis;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class AnnotatedValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/annotated");

    public string Handle(
        [NotNull] string? required,
        [NotNull] int? number,
        [MaybeNull] string optional,
        [MaybeNullWhen(false)] string maybe,
        [AllowNull] string allowed,
        [DisallowNull] string? disallowed)
    {
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(number);

        return $"{required} {number} {optional} {maybe} {allowed} {disallowed}";
    }
}
