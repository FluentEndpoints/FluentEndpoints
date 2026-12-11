using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class OptionalArrays : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/optional-arrays");

    public string Handle(
        int[]? ids,
        int?[] numbers,
        string[]? names,
        StringValues? tags,
        Uri?[] links,
        StringValues? more = null)
        => $"{Join(ids)} {Join(numbers)} {Join(names)} {tags?.Count}:{tags} {Join(links)} {more?.Count}:{more}";

    private static string Join<T>(T[]? items)
        => items is null ? "null" : $"[{string.Join(',', items.Select(item => item?.ToString() ?? "null"))}]";
}
