using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Faulty.BodyMembers;

sealed record TwoArrays(int[] Ids, string[] Names);

sealed class PostWithBodyMembers : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/grouped/faulty-bodies");

    public string Handle([AsParameters] TwoArrays arrays) => $"{arrays.Ids.Length}:{arrays.Names.Length}";
}
