using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class CountTags : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/tags");

    public int Handle(int[] ids, StringValues tags) => ids.Length + tags.Count;
}
