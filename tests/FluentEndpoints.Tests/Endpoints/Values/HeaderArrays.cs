using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class HeaderArrays : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/header-arrays");

    public string Handle(
        [FromHeader(Name = "X-Ids")] int[] ids,
        [FromHeader(Name = "X-Tags")] StringValues tags,
        [FromHeader(Name = "X-Opt")] StringValues? opt,
        [FromQuery(Name = "q")] string[] terms)
        => $"[{string.Join(',', ids)}] {tags.Count}:{tags} {opt?.Count}:{opt} [{string.Join(',', terms)}]";
}
