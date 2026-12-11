using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class Arrays : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/arrays");

    public string Handle(
        int[] ids,
        string[] names,
        StringValues tags,
        [FromHeader(Name = "X-Codes")] string[] codes)
        => $"[{string.Join(',', ids)}] [{string.Join(',', names)}] {tags.Count}:{tags} "
            + $"[{string.Join(',', codes)}]";
}
